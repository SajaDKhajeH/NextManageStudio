// Drafts release notes from the commits of a successful deploy and posts them to Studio.Api (no dependencies).
// This file is identical in the backend and frontend repositories; keep the two copies in step.
//
// Env: RELEASE_NOTES_REPO (backend|frontend), RELEASE_NOTES_API_URL, RELEASE_NOTES_KEY,
//      FROM_SHA (optional: start after this commit), DRY_RUN=true (print the payload, send nothing).
import { execFileSync } from 'node:child_process';

const REPO = process.env.RELEASE_NOTES_REPO;
const API = (process.env.RELEASE_NOTES_API_URL || '').trim().replace(/\/+$/, '');
const KEY = (process.env.RELEASE_NOTES_KEY || '').trim();
const FROM_INPUT = (process.env.FROM_SHA || '').trim();
const DRY_RUN = process.env.DRY_RUN === 'true';
const MAX_COMMITS = 300;

const CATEGORY = { feature: 1, improvement: 2, fix: 3 };
const SKIPPED_TYPES = new Set(['chore', 'ci', 'docs', 'doc', 'test', 'tests', 'build', 'style', 'refactor']);
const NON_PRODUCT_FILE = /(^|\/)(\.github|\.claude|tests?|docs?|graphify-out)\/|\.md$|(^|\/)\.(gitignore|gitattributes|claudeignore)$/i;
const AREAS = [
    [/sched|booking|appointment|shift/, 'نوبت‌دهی'],
    [/invoice|pay|cheque|cost|transaction|factor|deposit/, 'مالی'],
    [/notif|sms|message/, 'پیامک و اعلان'],
    [/project|track|stage|designer/, 'پروژه‌ها'],
    [/loyalty|club/, 'باشگاه مشتریان'],
    [/famil|customer|survey/, 'مشتریان'],
    [/report|dashboard|export|audit/, 'گزارش‌ها'],
    [/setting|basic|menu|auth|password|captcha|user|personnel|role/, 'تنظیمات و دسترسی']
];
// Security work is never announced by default: it is stored hidden, for the editor to decide.
const SECURITY = /secur|xss|csrf|injection|vulnerab|exploit|\bSEC-|امنیت/i;
const TRACKER_ID = /\s*[([]?\b(?:FE|SEC|MAJ|CRIT|MIN|OPS|PERSIST|DOM|API)(?:-[A-Z]+)*-[A-Z]*\d+\b[)\]]?/g;

class ApiUnavailable extends Error { }

const git = (args, input) => execFileSync('git', ['-c', 'core.quotepath=false', ...args],
    { encoding: 'utf8', input, maxBuffer: 256 * 1024 * 1024 });

function isAncestor(ancestor, descendant) {
    try { git(['merge-base', '--is-ancestor', ancestor, descendant]); return true; }
    catch (e) { if (e.status === 1) return false; throw e; }
}

function redact(text) {
    return text
        .replace(/\bhttps?:\/\/\S+/gi, '[link]')
        .replace(/[\w.+-]+@[\w-]+\.[\w.-]+/g, '[email]')
        .replace(/(?:\+|00)98[\s-]?9\d{9}|[0۰٠][9۹٩][0-9۰-۹٠-٩]{9}/g, '[phone]')
        .replace(/\b(password|pwd|secret|token|api[-_ ]?key)(\s*[=:]\s*)\S+/gi, '$1$2[removed]')
        .replace(/\b(?=[A-Za-z0-9+_=-]*\d)(?=[A-Za-z0-9+_=-]*[A-Za-z])[A-Za-z0-9+_=-]{24,}\b/g, '[removed]');
}

const cut = (text, max) => text.length <= max ? text : text.slice(0, max - 1) + '…';

function readCommits(range) {
    const files = new Map(git(['log', '--no-merges', '--name-only', '--format=%x1e%H', range])
        .split('\x1e').filter(Boolean)
        .map(block => {
            const [sha, ...names] = block.split('\n').filter(Boolean);
            return [sha, names];
        }));

    // Cherry-picked duplicates have the same patch id.
    const patchIds = new Map(git(['patch-id', '--stable'], git(['log', '--no-merges', '-p', '--format=commit %H', range]))
        .split('\n').filter(Boolean)
        .map(line => { const [patch, sha] = line.split(' '); return [sha, patch]; }));

    const seen = new Set();
    return git(['log', '--no-merges', '--reverse', '--format=%H%x1f%B%x1e', range])
        .split('\x1e').map(x => x.replace(/^\n/, '')).filter(x => x.includes('\x1f'))
        .map(record => {
            const [sha, message] = record.split('\x1f');
            const [subject, ...rest] = message.split('\n');
            return { sha, subject: subject.trim(), body: rest.join('\n').trim(), files: files.get(sha) || [] };
        })
        .filter(commit => {
            const patch = patchIds.get(commit.sha);
            if (!patch) return true;
            if (seen.has(patch)) return false;
            seen.add(patch);
            return true;
        });
}

/** Removes commits that are reverted within the same range, together with their reverts. */
function dropRevertPairs(commits) {
    const dropped = new Set();
    for (const commit of commits) {
        const reverted = /This reverts commit ([0-9a-f]{7,40})/.exec(commit.body)?.[1];
        const target = reverted && commits.find(x => x.sha.startsWith(reverted));
        if (target) { dropped.add(commit.sha); dropped.add(target.sha); }
    }
    return commits.filter(x => !dropped.has(x.sha));
}

// The seam for a smarter generator: takes commits, returns draft items.
function generateItems(commits) {
    const items = [];
    for (const commit of commits) {
        const note = commit.releaseNote;
        const match = /^([a-z]+)(?:\(([^)]*)\))?!?:\s*(.+)$/i.exec(commit.subject);
        const type = match?.[1].toLowerCase();

        if (!note) {
            if (SKIPPED_TYPES.has(type) || /^(bump .*version|merge )/i.test(commit.subject)) continue;
            if (commit.files.length && commit.files.every(f => NON_PRODUCT_FILE.test(f))) continue;
            if (!match) console.log(`::warning::Not a Conventional Commit: ${commit.sha.slice(0, 7)} ${redact(commit.subject)}`);
        }

        const isRevert = /^revert\b/i.test(commit.subject) || type === 'revert';
        const category = type === 'feat' || type === 'feature' ? CATEGORY.feature
            : type === 'fix' || type === 'bugfix' || type === 'hotfix' ? CATEGORY.fix
                : CATEGORY.improvement;
        const scope = (match?.[2] || '').toLowerCase();
        const title = redact(note || match?.[3] || commit.subject).replace(TRACKER_ID, '').trim() || redact(commit.subject);

        items.push({
            category,
            area: AREAS.find(([pattern]) => pattern.test(scope))?.[1] || 'عمومی',
            title: cut(title, 200),
            description: null,
            sourceShas: [commit.sha],
            visible: Boolean(note) || !(isRevert || SECURITY.test(`${commit.subject}\n${commit.body}`))
        });
    }
    return items;
}

function buildPayload(fromSha, toSha) {
    let commits = fromSha ? dropRevertPairs(readCommits(`${fromSha}..${toSha}`)) : [];

    // "Release-Note: skip" removes a commit entirely; any other text becomes its release note.
    commits = commits.flatMap(commit => {
        const note = /^Release-Note:\s*(.+)$/im.exec(commit.body)?.[1].trim();
        if (note && /^skip$/i.test(note)) return [];
        return [{ ...commit, releaseNote: note }];
    });

    if (commits.length > MAX_COMMITS) {
        console.log(`::warning::${commits.length} commits in range; only the newest ${MAX_COMMITS} are sent.`);
        commits = commits.slice(-MAX_COMMITS);
    }

    const items = generateItems(commits);
    return {
        repo: REPO,
        fromSha: fromSha || '',
        toSha,
        generator: 'rules',
        // Messages only: no diffs, authors or attribution trailers leave the runner.
        commits: commits.map(commit => ({
            sha: commit.sha,
            subject: cut(redact(commit.subject), 1000) || '(no subject)',
            body: cut(redact(commit.body.split('\n')
                .filter(line => !/^(co-authored-by|signed-off-by|claude-session|reviewed-by|acked-by|release-note):|^🤖/i.test(line))
                .join('\n').trim()), 2000)
        })),
        items
    };
}

// Temporary problems (network, server starting or offline, throttling) only warn: the next run covers the commits.
// Anything else (wrong key or URL, rejected payload) would stall forever unnoticed, so it fails this job.
async function api(path, init = {}) {
    let failure;
    for (let attempt = 1; attempt <= 5; attempt++) {
        let response, text;
        try {
            response = await fetch(`${API}${path}`, {
                ...init,
                headers: { 'X-Release-Key': KEY, 'Content-Type': 'application/json' },
                signal: AbortSignal.timeout(60_000)
            });
            text = await response.text();
        } catch (e) {
            failure = e.cause?.message || e.message;
        }
        if (response) {
            if (response.ok) {
                let result;
                try { result = JSON.parse(text); }
                catch { throw new Error(`${path} did not return JSON; check the API URL secret.`); }
                if (result.success) return result.data;
                throw new Error(`The API refused ${path}: ${result.message}`);
            }
            failure = `HTTP ${response.status} ${text.slice(0, 500)}`;
            if ([400, 401, 403, 413, 415].includes(response.status))
                throw new Error(`${path}: ${failure} (check the key secrets and that the deployed backend has release notes)`);
        }
        // The API may still be starting (and migrating) right after its own deploy.
        if (attempt < 5) await new Promise(resolve => setTimeout(resolve, attempt * 10_000));
    }
    throw new ApiUnavailable(`${path}: ${failure}`);
}

async function main() {
    if (REPO !== 'backend' && REPO !== 'frontend') throw new Error('RELEASE_NOTES_REPO must be backend or frontend.');
    if (!DRY_RUN && (!API || !KEY)) {
        console.log('::notice::Release notes are not configured for this branch (API URL / key secrets); nothing to do.');
        return;
    }

    const head = git(['rev-parse', 'HEAD']).trim();
    let from = FROM_INPUT;
    if (!from && API && KEY) from = (await api(`/ReleaseNote/Watermark?repo=${REPO}`))?.sha || '';

    if (from) {
        if (!/^[0-9a-f]{7,40}$/i.test(from)) throw new Error(`Not a commit id: ${from}`);
        try { from = git(['rev-parse', '--verify', `${from}^{commit}`]).trim(); }
        catch { throw new Error(`Commit ${from} is not in this history (force push?). Run the workflow with from_sha.`); }
        if (from === head) { console.log('No new commits.'); return; }
        if (!isAncestor(from, head)) {
            if (isAncestor(head, from)) { console.log('This commit is older than the last processed one; nothing to do.'); return; }
            throw new Error(`${from} is not an ancestor of ${head}. Run the workflow with from_sha.`);
        }
    } else {
        console.log('No starting point yet: recording the current commit as the baseline.');
    }

    const payload = buildPayload(from, head);
    console.log(`${payload.commits.length} commit(s), ${payload.items.length} draft item(s).`);

    if (DRY_RUN) { console.log(JSON.stringify(payload, null, 2)); return; }

    const added = await api('/ReleaseNote/Ingest', { method: 'POST', body: JSON.stringify(payload) });
    console.log(`Stored ${added} draft item(s).`);
}

main().catch(error => {
    if (error instanceof ApiUnavailable) {
        // The watermark did not move, so the next successful run covers these commits.
        console.log(`::warning::Release notes were not sent: ${error.message}`);
        return;
    }
    console.log(`::error::${error.message}`);
    process.exitCode = 1;
});

using System.Collections;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Storage;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Common;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Schedules;

internal static class ScheduleNotificationDoubles
{
    public static (IStudioUnitOfWork Uow, MemoryUow State) Create()
    {
        var uow = DispatchProxy.Create<IStudioUnitOfWork, MemoryUow>();
        return (uow, (MemoryUow)(object)uow);
    }
    public sealed class Tenant : ICurrentTenantService
    {
        public TenantContext CurrentTenant => new() { TenantId = 1 };
    }
    public sealed class User : ICurrentUserService
    {
        public long UserId => 1;
        public long UserRoleId => 1;
        public Roles Role => Roles.Admin;
        public bool IsStaffTeam => false;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("test");
    }
    public sealed class Sms : ISmsSender
    {
        public List<(int Tenant, string Mobile, string Text)> Sent { get; } = [];
        public bool Fail { get; set; }
        public Task<Result<SendSmsResult>> SendSmsAsync(int tenantId, string receiver, string text, CancellationToken ct)
        {
            Sent.Add((tenantId, receiver, text));
            return Task.FromResult(Fail ? Result<SendSmsResult>.Failed("fake rejection")
                : Result<SendSmsResult>.Ok(new SendSmsResult { MessageId = "fake", Cost = 0 }));
        }
        public Task<Result<SendSmsResult>> SendSmsOTPAsync(int tenantId, string receiver, string text, CancellationToken ct) => throw new NotSupportedException();
    }
}

public class MemoryUow : DispatchProxy
{
    private readonly Dictionary<string, object> sets = new();
    private long nextId = 1000;
    public int FailAt { get; set; }
    public int Saves { get; private set; }
    public int Commits { get; private set; }
    public int Rollbacks { get; private set; }
    public int DurableWorkCount { get; private set; }
    public List<string> Locks { get; } = [];
    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        if (method!.Name.StartsWith("get_"))
        {
            if (!sets.TryGetValue(method.Name, out var set))
                sets.Add(method.Name, set = Activator.CreateInstance(typeof(MemorySet<>).MakeGenericType(method.ReturnType.GenericTypeArguments[0]))!);
            return set;
        }
        if (method.Name == nameof(IUnitOfWork.ExecuteInTransactionAsync))
            return typeof(MemoryUow).GetMethod(nameof(Run))!.MakeGenericMethod(method.GetGenericArguments()).Invoke(this, args);
        if (method.Name == nameof(IUnitOfWork.BeginTransactionAsync))
            return Task.FromResult<IDbContextTransaction>(new TransactionDouble(this));
        if (method.Name == nameof(IUnitOfWork.AcquireExclusiveLockAsync))
        {
            Locks.Add((string)args![0]!);
            return Task.CompletedTask;
        }
        if (method.Name == nameof(IUnitOfWork.SaveChangesAsync))
        {
            Saves++;
            if (Saves == FailAt)
                return Task.FromResult(Result.Failed("simulated save failure"));
            foreach (var set in sets.Values.Cast<IMemorySet>())
                foreach (var row in set.Values.OfType<BaseTenantEntity>())
                {
                    if (row.Id == 0) row.Id = nextId++;
                    if (row.TenantId == 0) row.TenantId = 1;
                }
            return Task.FromResult(Result.Ok());
        }
        if (method.Name is nameof(IDisposable.Dispose) or nameof(IStudioUnitOfWork.UseTenant)) return null;
        throw new NotSupportedException(method.Name);
    }
    public async Task<T> Run<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct) where T : Result
    {
        var result = await operation(ct);
        if (result.Success) Commit(); else Rollbacks++;
        return result;
    }
    private void Commit()
    {
        Commits++;
        DurableWorkCount = sets.TryGetValue("get_NotificationSchedules", out var set) ? ((MemorySet<NotificationSchedule>)set).Rows.Count : 0;
    }
    private sealed class TransactionDouble(MemoryUow state) : IDbContextTransaction
    {
        private bool finished;
        public Guid TransactionId { get; } = Guid.NewGuid();
        public void Commit() { state.Commit(); finished = true; }
        public Task CommitAsync(CancellationToken ct = default) { Commit(); return Task.CompletedTask; }
        public void Rollback() { if (!finished) state.Rollbacks++; finished = true; }
        public Task RollbackAsync(CancellationToken ct = default) { Rollback(); return Task.CompletedTask; }
        public void Dispose() { if (!finished) Rollback(); }
        public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
    }
}

internal interface IMemorySet { IEnumerable Values { get; } }
public sealed class MemorySet<T> : DbSet<T>, IQueryable<T>, IAsyncEnumerable<T>, IMemorySet where T : class
{
    public List<T> Rows { get; } = [];
    IEnumerable IMemorySet.Values => Rows;
    public override IEntityType EntityType => throw new NotSupportedException();
    private IQueryable<T> Query => new AsyncRows<T>(Rows);
    Type IQueryable.ElementType => typeof(T);
    Expression IQueryable.Expression => Query.Expression;
    IQueryProvider IQueryable.Provider => new AsyncProvider(Query.Provider);
    IEnumerator<T> IEnumerable<T>.GetEnumerator() => Rows.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => Rows.GetEnumerator();
    public override IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken ct = default) => new AsyncEnumerator<T>(Rows.GetEnumerator());
    public override EntityEntry<T> Add(T entity) { Rows.Add(entity); return null!; }
    public override void AddRange(IEnumerable<T> entities) => Rows.AddRange(entities);
    public override void AddRange(params T[] entities) => Rows.AddRange(entities);
    public override EntityEntry<T> Remove(T entity) { Rows.Remove(entity); return null!; }
    public override void RemoveRange(IEnumerable<T> entities) { foreach (var entity in entities.ToArray()) Rows.Remove(entity); }
}
internal sealed class AsyncRows<T> : EnumerableQuery<T>, IAsyncEnumerable<T>, IQueryable<T>
{
    public AsyncRows(IEnumerable<T> rows) : base(rows) { }
    public AsyncRows(Expression expression) : base(expression) { }
    IQueryProvider IQueryable.Provider => new AsyncProvider(this);
    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken ct = default) => new AsyncEnumerator<T>(this.AsEnumerable().GetEnumerator());
}
internal sealed class AsyncProvider(IQueryProvider inner) : IAsyncQueryProvider
{
    public IQueryable CreateQuery(Expression expression) => (IQueryable)Activator.CreateInstance(typeof(AsyncRows<>).MakeGenericType(expression.Type.GetGenericArguments()[0]), expression)!;
    public IQueryable<TElement> CreateQuery<TElement>(Expression expression) => new AsyncRows<TElement>(expression);
    public object? Execute(Expression expression) => inner.Execute(expression);
    public TResult Execute<TResult>(Expression expression) => inner.Execute<TResult>(expression);
    public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken ct = default)
    {
        var type = typeof(TResult).GenericTypeArguments[0];
        var value = typeof(IQueryProvider).GetMethods().Single(x => x.Name == nameof(Execute) && x.IsGenericMethod)
            .MakeGenericMethod(type).Invoke(inner, [expression]);
        return (TResult)typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(type).Invoke(null, [value])!;
    }
}
internal sealed class AsyncEnumerator<T>(IEnumerator<T> inner) : IAsyncEnumerator<T>
{
    public T Current => inner.Current;
    public ValueTask<bool> MoveNextAsync() => ValueTask.FromResult(inner.MoveNext());
    public ValueTask DisposeAsync() { inner.Dispose(); return ValueTask.CompletedTask; }
}

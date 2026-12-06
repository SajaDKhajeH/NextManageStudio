using Studio.Shared.Extentions;

namespace Studio.Application.Common.Abstractions;

/// <summary>
/// Chooses which parents an SMS is delivered to. A message enabled for only one parent falls back to the other
/// parent's mobile when the intended parent cannot be reached, so the family still receives it; messages enabled
/// for both parents keep going to every parent with a valid mobile. Only parents that exist and have a canonical
/// mobile are returned, so an unreachable family never produces a recipient (and never throws).
/// </summary>
public static class ParentRecipientResolver
{
    /// <summary>One parent as read for the message; <see cref="SameTenant"/> rejects cross-tenant numbers.</summary>
    public readonly record struct Parent(long? PersonId, string Mobile, bool SameTenant = true)
    {
        /// <summary>The parent exists, belongs to the tenant and has a canonical mobile, so they can be texted.</summary>
        public bool CanReceive => PersonId.HasValue && SameTenant && Mobile.IsValidMobile();
    }

    /// <summary>Selected parents in delivery order; empty when neither parent can receive the message.</summary>
    public static IReadOnlyList<Parent> Resolve(bool sendToFather, bool sendToMother, Parent father, Parent mother)
    {
        if (sendToFather && sendToMother)
            return Both(father, mother);
        if (sendToFather)
            return Single(father, mother);
        if (sendToMother)
            return Single(mother, father);
        return [];
    }

    /// <summary>Both parents enabled: text each one that can receive, de-duplicating a shared person id.</summary>
    private static IReadOnlyList<Parent> Both(Parent father, Parent mother)
    {
        var selected = new List<Parent>(2);
        if (father.CanReceive)
            selected.Add(father);
        if (mother.CanReceive && selected.All(x => x.PersonId != mother.PersonId))
            selected.Add(mother);
        return selected;
    }

    /// <summary>One parent enabled: prefer them, otherwise use the other parent as the fallback contact.</summary>
    private static IReadOnlyList<Parent> Single(Parent intended, Parent fallback)
    {
        if (intended.CanReceive)
            return [intended];
        if (fallback.CanReceive)
            return [fallback];
        return [];
    }
}

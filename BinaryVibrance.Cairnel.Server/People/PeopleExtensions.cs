using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.People;

internal static class PeopleExtensions
{
	extension(Role role)
	{
		public May May => role switch
		{
			Role.Look => May.Read,
			Role.Sort => May.Read | May.Work,
			Role.Run => May.Read | May.Work | May.Describe | May.Run | May.Confirm,
			_ => May.Nothing,
		};
	}

	extension(Person person)
	{
		/// <summary>What they may do whichever game it is about.</summary>
		public May May => May.Enter | (person.IsOwner ? May.Own | May.Add : May.Nothing) | (person.AddsGames ? May.Add : May.Nothing);
	}
}

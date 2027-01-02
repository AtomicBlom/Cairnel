namespace BinaryVibrance.Cairnel.Command;

internal sealed record Plan(string Name, int Version, string Title, string Text, DateTime When, IReadOnlyList<PlanPart> Parts, string? By, string? As, Closing? Closed)
{
	/// <summary>The one that a part is in, and that part.</summary>
	/// <param name="name">What the part goes by, with its plan in front.</param>
	public static async Task<(Plan Plan, PlanPart? Part)> With(Server server, string name)
	{
		if (name.Split('/') is not [var of, { Length: > 0 }])
			throw new Trouble($"{name} is no part of a plan. Those are called as in the-flood/the-dam.");
		var plan = await Of(server, of);
		return (plan, plan.Parts.FirstOrDefault(part => part.Name == name));
	}

	public static async Task<Plan> Of(Server server, string name) => await server.Find<Plan>($"plans/{PageFile.NameOf(name)}") ?? throw new Trouble($"There is no plan {name}. `cairnel plan {name} <title> <file>` begins one.");
}

internal sealed record PlanPart(string Name, string Title, Step Step, SettledPage? Page, IReadOnlyList<int>? Questions)
{
	/// <summary>What it goes by within its plan.</summary>
	public string Short => Name.Split('/')[^1];
}

/// <summary>How far a part of a plan is.</summary>
internal enum Step { ToWrite, Asked, Agreed, Built }

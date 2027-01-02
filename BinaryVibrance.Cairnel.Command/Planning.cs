using System.Text.RegularExpressions;

namespace BinaryVibrance.Cairnel.Command;

/// <summary>Writes plans, and puts their parts to whoever runs the game, each as a question of its own.</summary>
internal sealed partial class Planning(Server server, Telling telling)
{
	/// <summary>Begin a plan, or have it say something else.</summary>
	/// <param name="text">What it is for, or null if that stays.</param>
	/// <param name="order">The names of its parts as they should follow each other, or null if that stays. Those that aren't there are taken out.</param>
	public async Task Write(string name, string? title, string? text, IReadOnlyList<string>? order, string? who)
	{
		var plan = await server.Find<Plan>($"plans/{PageFile.NameOf(name)}");
		if (order?.FirstOrDefault(one => plan?.Parts.Any(part => part.Short == one) is not true) is { } missing)
			throw new Trouble($"There is no part {name}/{missing}. `cairnel part {name}/{missing} <title>` adds it.");
		telling.Line(await server.Ask<Plan>(HttpMethod.Put, $"plans/{name}", new { was = plan?.Version ?? 0, title, text, parts = order?.Select(one => ToKeep(plan!.Parts.First(part => part.Short == one))), @as = who }));
	}

	/// <summary>Say that there is nothing left to do for a plan, or that there is after all.</summary>
	public async Task Close(string name, string? why)
	{
		var path = $"plans/{(await Plan.Of(server, name)).Name}/closed";
		await (why is null ? server.Do(HttpMethod.Delete, path) : server.Do(HttpMethod.Put, path, new { text = why }));
	}

	/// <summary>Have a plan have a part, which is still to be written.</summary>
	public async Task Name(string name, string title, string? who)
	{
		var (plan, part) = await Plan.With(server, name);
		if (part?.Page is { Parts.Count: > 0 })
			throw new Trouble($"{name} has been agreed, so its title only changes by a yes.");
		var its = new { name = name.Split('/')[1], title };
		var parts = part is null ? [.. plan.Parts.Select(ToKeep), its] : plan.Parts.Select(one => one == part ? its : ToKeep(one));
		await server.Do(HttpMethod.Put, $"plans/{plan.Name}", new { was = plan.Version, parts, @as = who });
	}

	/// <summary>Suggest what a part is to say. If that is being asked already, this takes the place of what was suggested, and whatever isn't said again stays as it was there.</summary>
	/// <param name="called">What the part is called.</param>
	/// <param name="comesTo">What a yes comes to, in a line, or null if that is what the part is called.</param>
	/// <param name="its">What it would say.</param>
	/// <param name="pages">What else is different after a yes.</param>
	/// <param name="others">Other ways to go about it.</param>
	public async Task Suggest(PageFile its, string called, string? comesTo, string why, IReadOnlyList<PageFile> pages, IReadOnlyList<string> others, string? who)
	{
		if (its.Text.Length > 0 && !HowToTell().IsMatch(its.Text))
			throw new Trouble($"{its.Name} has to say how whoever builds it can tell that it is right, below a heading such as \"## How to tell that it is right\". Without that nobody can say yes to it.");
		var (plan, part) = await Plan.With(server, its.Name);
		if (part is null)
			await Name(its.Name, called, who);
		if (its.Was == 0 && part?.Page is { } page)
			throw new Trouble($"{its.Name} has been agreed already, so begin with what it says: cairnel page {its.Name} <file>. That was changed last by {page.Version}.");
		var (asked, suggestion) = await Find(part);
		if (asked is null && part?.Questions is { Count: > 0 } open)
			asked = open.Count == 1 ? await server.Get<Question>($"questions/{open[0]}") : throw new Trouble($"{string.Join(", ", open)} are all open about {its.Name}. Answer each with `cairnel suggest <number>`, or close those that this settles.");
		var was = suggestion?.Settles;
		var left = (was?.Pages ?? []).Where(edit => edit.Name != its.Name && pages.All(page => page.Name != edit.Name)).ToList();
		var settles = new { pages = pages.Prepend(its with { Title = called, GoesBy = its.GoesBy ?? was?.Pages.First(edit => edit.Name == its.Name).GoesBy }).Concat(left.Select(ToSay)), was?.On, was?.IsSlip };
		var ways = others.Count > 0 ? others : suggestion?.Others;
		var otherSettles = suggestion?.OtherSettles?.Where(way => ways!.Contains(way.Key)).ToDictionary(static way => way.Key, static way => (object)new { way.Value.Why, pages = way.Value.Pages.Select(ToSay), way.Value.On, way.Value.IsSlip });
		var question = asked?.Number ?? (await server.Ask<Question>(HttpMethod.Post, "questions", new { title = called, text = $"It is a part of the plan “{plan.Title}”.", pages = (string[])[its.Name], @as = who })).Number;
		var what = new { title = comesTo ?? called, text = why, @as = who, version = suggestion?.Version, others = ways, settles, otherSettles, asks = suggestion?.Asks, after = suggestion?.After };
		var path = $"questions/{question}/suggestions";
		try
		{
			var made = await server.Ask<Suggestion>(suggestion is null ? HttpMethod.Post : HttpMethod.Put, suggestion is null ? path : $"{path}/{suggestion.Number}", what);
			telling.Say($"It is {question}/{made.Number}, and waits for whoever runs the game.{(left.Count > 0 ? $" It still changes {string.Join(" and ", left.Select(static edit => edit.Name))} as well, as before." : "")}");
		}
		catch (Trouble) when (asked is null)
		{
			// Nobody can say anything to a question that nothing is suggested for
			await server.Do(HttpMethod.Put, $"questions/{question}/closed", new { text = "What was to be suggested for it couldn't be." });
			throw;
		}
	}

	/// <summary>What is being suggested for a part, with the question that it is suggested for, if anything is.</summary>
	public async Task<(Question? Question, Suggestion? Suggestion)> Find(PlanPart? part)
	{
		foreach (var number in part?.Questions ?? [])
		{
			var question = await server.Get<Question>($"questions/{number}");
			if (question.Suggestions?.LastOrDefault(one => one is { IsOpen: true, Answer: not { Says: Says.Yes } } && one.Settles?.Pages.Any(edit => edit.Name == part!.Name) is true) is { } suggestion)
				return (question, suggestion);
		}
		return (null, null);
	}

	private static PageFile ToSay(Edit edit) => new(edit.Name, edit.Title, edit.Was, edit.GoesBy, edit.Text);

	private static object ToKeep(PlanPart part) => new { name = part.Short, title = part.Title };

	[GeneratedRegex(@"^#{1,6}\s.*\bhow to tell\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Multiline)]
	private static partial Regex HowToTell();
}

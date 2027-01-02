namespace BinaryVibrance.Cairnel.Server.Settled;

/// <summary>A change to what is settled, that whoever runs the game said yes to. None is ever changed or taken out: another one overturns it.</summary>
/// <param name="Number">Counted along with the bug reports and the questions, so that no two of any of them have the same.</param>
/// <param name="Title">What it comes to, in short.</param>
/// <param name="Why">The reason.</param>
/// <param name="Pages">What it changed.</param>
/// <param name="Question">The question that it answers.</param>
/// <param name="Suggestion">The suggestion that was said yes to.</param>
/// <param name="Message">The message that said so.</param>
/// <param name="By">Who did, or null if it was the key that speaks for whoever runs the game.</param>
/// <param name="Said">What they said along with it.</param>
/// <param name="On">When it was settled already, if it was only written down here.</param>
/// <param name="IsSlip">Whether it only put a slip of the pen right.</param>
/// <param name="Overturns">The decisions of which it took something away.</param>
/// <param name="Built">That it is so in the game now, if it is.</param>
public sealed record Decision(int Number, DateTime When, string Title, string Why, IReadOnlyList<Edit> Pages, int Question, int Suggestion, string Message, string? By = null, string? Said = null, DateOnly? On = null, bool IsSlip = false, IReadOnlyList<int>? Overturns = null, Built? Built = null);

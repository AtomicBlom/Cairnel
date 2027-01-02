namespace BinaryVibrance.Cairnel.Server.Openers;

/// <summary>What opens the suggestions of a game, as whoever runs it says.</summary>
public sealed class OpenerStore
{
	private readonly string _path;
	private readonly Lock _lock = new();
	private IReadOnlyList<Opener> _all;

	public OpenerStore(string path)
	{
		_path = path;
		_all = File.Exists(path) ? Json.Read<IReadOnlyList<Opener>>(path) : [];
	}

	public IReadOnlyList<Opener> All => _all;

	/// <summary>Have these be all that there are.</summary>
	public void Put(IReadOnlyList<Opener> all)
	{
		lock (_lock)
		{
			Json.Write(_path, all);
			_all = all;
		}
	}
}

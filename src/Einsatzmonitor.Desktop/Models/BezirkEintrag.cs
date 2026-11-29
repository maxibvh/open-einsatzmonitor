namespace Einsatzmonitor.Desktop.Models;

public sealed class BezirkEintrag
{
	public int Id { get; }

	public string Name { get; }

	public BezirkEintrag(int id, string name)
	{
		Id = id;
		Name = name;
	}

	public override string ToString()
	{
		return Name;
	}
}

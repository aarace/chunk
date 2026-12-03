using Chunk.Core.Commands;

namespace Chunk.Core.Quotes;

public class GooniesCommand : IBotCommand
{
    public static readonly IReadOnlyList<(string Quote, string Character)> Quotes =
    [
        ("Goonies never say die!", "Mikey"),
        ("Hey, you guys!", "Sloth"),
        ("Baby Ruth!", "Sloth"),
        ("Sloth love Chunk!", "Sloth"),
        ("Down here, it's our time. It's our time down here.", "Mikey"),
        ("Booby traps!", "Data"),
        ("I'm setting booty traps.", "Data"),
        ("Pinchers of peril!", "Data"),
        ("Slick shoes!", "Data"),
        ("In third grade, I cheated on my history exam.", "Chunk"),
        ("I'm gonna hit you so hard that when you wake up your clothes will be out of style!", "Brand"),
        ("No pen. No write. No sign!", "Mouth"),
        ("No! I want the veal scalopini.", "Mouth"),
        ("I want a good fettucini alfredo. I want a bottle of fettucine, a 1981.", "Mouth"),
        ("The only thing we serve is tongue. Do you boys like tongue?", "Mama Fratelli"),
        ("Andy, you goonie!", "Troy"),
        ("No! I only dropped you once! Maybe twice!", "Mama Fratelli"),
        ("Can I take piano lessons?", "Andy"),
        ("Mikey, Mikey, this ain't the kind of place you want to go to the bathroom in.", "Chunk"),
        ("You know your voice is kind of nice when your mouth isn't screwing it up.", "Stef"),
        ("Yeah and your looks are kind of pretty. When your face isn't screwing it up.", "Mouth"),
        ("It's a stiff!!!", "Chunk"),
        ("Data's okay! Data's quite tired of falling and Data's tired of skeletons!", "Data"),
        ("Mikey! Mikey! Come on and make me feel like a woman! Come on and give me a nice lickery kiss!", "Mouth"),
        ("Follow them size five's!", "Mama Fratelli"),
        ("Zitto. Zitto, stupido. Non hai capito niente.", "Mama Fratelli"),
    ];

    private readonly Random _random;
    private int _last = -1;

    public GooniesCommand(Random? random = null)
    {
        _random = random ?? Random.Shared;
    }

    public string Name => "goonies";
    public string Usage => "goonies";
    public string Category => CommandCategory.Fun;
    public string Description => "a random Goonies quote";

    public Task<BotReply> ExecuteAsync(string args, CancellationToken cancellationToken)
    {
        // Never repeat the previous quote back to back. Shared across channels, which is fine for a singleton.
        // Pick from the other quotes by skipping over the previous one's slot.
        var index = _last < 0 ? _random.Next(Quotes.Count) : _random.Next(Quotes.Count - 1);
        if (_last >= 0 && index >= _last)
        {
            index++;
        }
        _last = index;

        var (quote, character) = Quotes[index];
        return Task.FromResult<BotReply>($"> {quote}\n— {character}");
    }
}

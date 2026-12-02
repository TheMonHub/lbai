using System.Collections.Generic;
using Godot;
using Godot.Collections;
using livebyai.scripts.autorun;
using livebyai.scripts.non_godot;

namespace livebyai.scripts
{
    public class Start : Node
    {
        // ReSharper disable once AsyncVoidMethod
        public override async void _Ready()
        {
            var queryString = GetUrlQuery();

            GD.Print("Join code: " + queryString.Code);

            var token = EmbedHelper.ReadEmbeddedResource("livebyai.token.txt");

            var judge = Judge.Instance;
            judge.Initialize(token);

            var otherPlayers = new List<Player>
            {
                new Player("Rykou", "A gay kitty"),
                new Player("Rex", "Rykou's husband")
            };

            var result = await judge.JudgeAction(
                new Player("Saro", "Young man that is very fast"),
                otherPlayers,
                "You forgot to do your homework",
                "Copy it off Rykou"
            );

            GD.Print(result.Story);
            GD.Print("Survived: " + result.Survived);
        }

        private static WebQuery GetUrlQuery()
        {
            var json = JavaScript.Eval(
                "JSON.stringify(Object.fromEntries(new URLSearchParams(window.location.search)))"
            );

            if (json == null)
                return new WebQuery();

            var parsed = JSON.Parse(json.ToString());

            if (parsed.Error != Error.Ok)
            {
                GD.PushWarning("Failed to parse URL query JSON.");
                return new WebQuery();
            }

            if (!(parsed.Result is Dictionary data))
                return new WebQuery();

            return new WebQuery
            {
                Code = data.Contains("Code")
                    ? data["Code"].ToString()
                    : data.Contains("code")
                        ? data["code"].ToString()
                        : ""
            };
        }
    }

    public class WebQuery
    {
        public string Code { get; set; } = "";
    }
}

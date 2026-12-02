using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Array = Godot.Collections.Array;
using Dictionary = Godot.Collections.Dictionary;

namespace livebyai.scripts.autorun
{
    public partial class Judge : Node
    {
        public static Judge Instance { get; private set; }
        
        private HTTPRequest _http;
        private string _apiKey;

        private TaskCompletionSource<HttpResult> _requestCompletion;

        private class HttpResult
        {
            public int Result;
            public int ResponseCode;
            public string Body;
        }

        public override void _Ready()
        {
            Instance = this;
            
            _http = new HTTPRequest();
            AddChild(_http);

            _http.Connect(
                "request_completed",
                this,
                nameof(on_request_completed)
            );
        }

        public void Initialize(string apiKey)
        {
            _apiKey = apiKey;
        }

        private Task<HttpResult> SendRequest(
            string url,
            string[] headers,
            string body)
        {
            if (_requestCompletion != null)
                throw new Exception("A Gemini request is already running.");

            _requestCompletion = new TaskCompletionSource<HttpResult>();

            var error = _http.Request(
                url,
                headers,
                true,
                HTTPClient.Method.Post,
                body
            );

            if (error == Error.Ok) return _requestCompletion.Task;
            _requestCompletion.TrySetException(
                new Exception("Could not start HTTP request: " + error)
            );

            _requestCompletion = null;
            return Task.FromException<HttpResult>(
                new Exception("Could not start HTTP request: " + error)
            );

        }

        // ReSharper disable once UnusedMember.Local
        private void on_request_completed(
            int result,
            int responseCode,
            // ReSharper disable once UnusedParameter.Local
            string[] headers,
            byte[] body)
        {
            if (_requestCompletion == null)
                return;

            var completion = _requestCompletion;
            _requestCompletion = null;

            completion.TrySetResult(new HttpResult
            {
                Result = result,
                ResponseCode = responseCode,
                Body = body != null ? Encoding.UTF8.GetString(body) : string.Empty
            });
        }

        public async Task<SurvivalResult> JudgeAction(
            Player player,
            List<Player> otherPlayers,
            string scenario,
            string playerAction)
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
                throw new Exception("Gemini API key is missing.");

            var playerReferences = string.Join("\n\n", otherPlayers
                .Select(p =>
                    "- NAME: " + p.Name +
                    "\n  DESCRIPTION: " + p.Description
                ));

            var contents =
                "PLAYER REFERENCES:\n" + playerReferences + "\n\n" +
                "PLAYER NAME:\n" + player.Name + "\n\n" +
                "PLAYER DESCRIPTION:\n" + player.Description + "\n\n" +
                "PLAYER ACTION:\n" + playerAction;

            var body = new Dictionary
            {
                ["contents"] = new Array
                {
                    new Dictionary
                    {
                        ["parts"] = new Array
                        {
                            new Dictionary
                            {
                                ["text"] = contents
                            }
                        }
                    }
                },

                ["systemInstruction"] = new Dictionary
                {
                    ["parts"] = new Array
                    {
                        new Dictionary
                        {
                            ["text"] = SystemInstruction + "\n\n" +
                                       "SCENARIO:\n" + scenario + "\n\n"
                        }
                    }
                },

                ["generationConfig"] = new Dictionary
                {
                    ["maxOutputTokens"] = 500,
                    ["responseMimeType"] = "application/json"
                }
            };

            var url =
                "https://generativelanguage.googleapis.com/v1beta/models/" +
                "gemini-3.5-flash-lite:generateContent?key=" +
                Uri.EscapeDataString(_apiKey);

            var headers = new[]
            {
                "Content-Type: application/json"
            };

            var httpResult = await SendRequest(
                url,
                headers,
                JSON.Print(body)
            );

            if (httpResult.Result != (int)HTTPRequest.Result.Success)
            {
                throw new Exception(
                    "HTTP request failed: " + httpResult.Result
                );
            }

            if (httpResult.ResponseCode < 200 ||
                httpResult.ResponseCode >= 300)
            {
                throw new Exception(
                    "Gemini API error (" +
                    httpResult.ResponseCode + "): " +
                    httpResult.Body
                );
            }

            var parsed = JSON.Parse(httpResult.Body);

            if (parsed.Error != Error.Ok)
                throw new Exception("Could not parse Gemini response.");

            if (!(parsed.Result is Dictionary responseData) ||
                !responseData.Contains("candidates") ||
                !(responseData["candidates"] is Array candidates) ||
                candidates.Count == 0)
            {
                throw new Exception("Gemini returned no candidates.");
            }

            if (!(candidates[0] is Dictionary candidate) || !candidate.Contains("content"))
                throw new Exception("Gemini returned invalid candidate data.");

            if (!(candidate["content"] is Dictionary content) || !content.Contains("parts"))
                throw new Exception("Gemini returned no content parts.");

            if (!(content["parts"] is Array parts))
                throw new Exception("Gemini returned invalid content parts.");

            var generatedJson = string.Concat(
                parts.Cast<Dictionary>()
                    .Select(p =>
                        p.Contains("text")
                            ? p["text"].ToString()
                            : ""
                    )
            );

            var resultJson = JSON.Parse(generatedJson);

            if (resultJson.Error != Error.Ok)
                throw new Exception("Gemini returned invalid JSON: " + generatedJson);

            if (!(resultJson.Result is Dictionary data))
                throw new Exception("Gemini response is not an object.");

            var survivalResult = new SurvivalResult
            {
                Story = data.Contains("Story")
                    ? data["Story"].ToString()
                    : data.Contains("story")
                        ? data["story"].ToString()
                        : "",

                Survived = data.Contains("Survived")
                    ? (bool)data["Survived"]
                    : data.Contains("survived") &&
                      (bool)data["survived"]
            };

            if (!responseData.Contains("usageMetadata") ||
                !(responseData["usageMetadata"] is Dictionary usage))
                return string.IsNullOrWhiteSpace(survivalResult.Story)
                    ? throw new Exception("Story is empty.")
                    : survivalResult;
            var promptTokens = usage.Contains("promptTokenCount")
                ? Convert.ToInt32(usage["promptTokenCount"])
                : 0;

            var outputTokens = usage.Contains("candidatesTokenCount")
                ? Convert.ToInt32(usage["candidatesTokenCount"])
                : 0;

            var thoughtTokens = usage.Contains("thoughtsTokenCount")
                ? Convert.ToInt32(usage["thoughtsTokenCount"])
                : 0;

            var totalTokens = usage.Contains("totalTokenCount")
                ? Convert.ToInt32(usage["totalTokenCount"])
                : 0;

            GD.Print(
                $"Gemini Tokens -> Prompt: {promptTokens}, " +
                $"Output: {outputTokens}, " +
                $"Thoughts: {thoughtTokens}, " +
                $"Total: {totalTokens}"
            );

            return string.IsNullOrWhiteSpace(survivalResult.Story)
                ? throw new Exception("Story is empty.")
                : survivalResult;
        }
    }

    public class SurvivalResult
    {
        public string Story { get; set; } = "";
        public bool Survived { get; set; }
    }

    public class Player
    {
        public string Name { get; }
        public string Description { get; }

        public Player(string name, string description)
        {
            Name = name;
            Description = description;
        }
    }
}
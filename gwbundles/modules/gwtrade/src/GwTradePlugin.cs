// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Torch;
using Torch.API;

namespace GwTrade
{
    public class TradeConfig
    {
        // Where the website keeps its bills. Must end with a slash.
        public string QuoteBaseUrl = "https://greg071707.github.io/goldens-wasteland-component-trade/quotes/";

        // Discord webhook for the admin status channel. Leave empty to skip.
        public string WebhookUrl = "";

        // Optional: post through a Discord bot so each PAID line gets a "Mark done" button.
        // BotToken is the bot's token, ChannelId is the admin channel's id. Leave empty to use the webhook only.
        public string BotToken = "";
        public string ChannelId = "";

        // A cargo container whose name contains this word counts as a trade box.
        public string TradeLabel = "TRADE";

        // !pt reaches trade boxes within this many metres of the player.
        public int TradeRange = 500;

        // !pb reaches base cargo within this many metres. 0 means the server's sync (render) distance.
        public int BaseRange = 0;

        // The fee item. The amount comes from the bill.
        public string FeeType = "MyObjectBuilder_Ingot";
        public string FeeSubtype = "Uranium";

        // false: !pt only takes from trade boxes owned by you, your faction, or nobody.
        // true: !pt takes from any trade box in range, whoever owns it.
        public bool TradeAnyOwner = false;
    }

    public class PaidEntry
    {
        public string Player;
        public string Faction;
        public string Via;
        public long Time;
    }

    public class Bill
    {
        public string Id;
        public string Name;
        public string Player;
        public string Faction;
        public long Fee;
        public List<KeyValuePair<string, long>> Rows = new List<KeyValuePair<string, long>>();
    }

    public class GwTradePlugin : GwBundles.Core.GwModule
    {
        public static GwTradePlugin Instance;
        public TradeConfig Config = new TradeConfig();

        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        private readonly object _lock = new object();
        private Dictionary<string, PaidEntry> _paid = new Dictionary<string, PaidEntry>();
        private string _cfgPath;
        private string _paidPath;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            Http.DefaultRequestHeaders.UserAgent.ParseAdd("GwTrade/1.0");
            _cfgPath = Path.Combine(StoragePath, "GwTrade.json");
            _paidPath = Path.Combine(StoragePath, "GwTradePaid.json");

            if (File.Exists(_cfgPath))
            {
                try { Config = JsonConvert.DeserializeObject<TradeConfig>(File.ReadAllText(_cfgPath)) ?? new TradeConfig(); }
                catch { Config = new TradeConfig(); }
            }
            File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented));

            if (File.Exists(_paidPath))
            {
                try { _paid = JsonConvert.DeserializeObject<Dictionary<string, PaidEntry>>(File.ReadAllText(_paidPath)) ?? _paid; }
                catch { }
            }
        }

        public bool IsPaid(string id)
        {
            lock (_lock) return _paid.ContainsKey(id);
        }

        public void MarkPaid(string id, PaidEntry e)
        {
            lock (_lock)
            {
                _paid[id] = e;
                File.WriteAllText(_paidPath, JsonConvert.SerializeObject(_paid, Formatting.Indented));
            }
        }

        // Reads one bill from the website. Runs off the game thread.
        public async Task<Bill> FetchBill(string id)
        {
            var resp = await Http.GetAsync(Config.QuoteBaseUrl + id + ".json");
            if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
            resp.EnsureSuccessStatusCode();
            var j = JObject.Parse(await resp.Content.ReadAsStringAsync());
            var q = j["quote"];
            var b = new Bill
            {
                Id = id,
                Name = (string)q["name"],
                Player = (string)j["meta"]["player"],
                Faction = (string)j["meta"]["faction"],
                Fee = q["fee"] != null ? (long)q["fee"][1] : 0
            };
            foreach (var r in q["rows"])
                b.Rows.Add(new KeyValuePair<string, long>((string)r["id"], (long)r["need"]));
            return b;
        }

        // Posts a status line to the admin channel. Runs off the game thread.
        public async Task Notify(string text)
        {
            if (!string.IsNullOrWhiteSpace(Config.BotToken) && !string.IsNullOrWhiteSpace(Config.ChannelId))
            {
                try
                {
                    var m = System.Text.RegularExpressions.Regex.Match(text ?? "", "PAID #([A-Za-z0-9]+)");
                    var id = m.Success ? m.Groups[1].Value : "x";
                    var body = JsonConvert.SerializeObject(new
                    {
                        content = text,
                        allowed_mentions = new { parse = new string[0] },
                        components = new object[]
                        {
                            new
                            {
                                type = 1,
                                components = new object[]
                                {
                                    new { type = 2, style = 3, label = "Mark done", custom_id = "done:" + id }
                                }
                            }
                        }
                    });
                    var req = new HttpRequestMessage(HttpMethod.Post,
                        "https://discord.com/api/v10/channels/" + Config.ChannelId.Trim() + "/messages");
                    req.Headers.TryAddWithoutValidation("Authorization", "Bot " + Config.BotToken.Trim());
                    req.Content = new StringContent(body, Encoding.UTF8, "application/json");
                    var resp = await Http.SendAsync(req);
                    if (resp.IsSuccessStatusCode) return;
                }
                catch { }
            }

            if (string.IsNullOrWhiteSpace(Config.WebhookUrl)) return;
            try
            {
                var body = JsonConvert.SerializeObject(new
                {
                    content = text,
                    allowed_mentions = new { parse = new string[0] }
                });
                await Http.PostAsync(Config.WebhookUrl, new StringContent(body, Encoding.UTF8, "application/json"));
            }
            catch { }
        }
    }
}

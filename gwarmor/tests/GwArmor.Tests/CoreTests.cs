// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GwArmor.Core;
using Newtonsoft.Json;
using Xunit;

namespace GwArmor.Tests
{
    public class CoreTests
    {
        // blocks.json: the armor-like blocks from the optimizer site's blockdata.json (vanilla + Golden's Building Blocks Mod 6572679).
        static readonly Lazy<Catalog> Cat = new Lazy<Catalog>(() =>
            new Catalog(JsonConvert.DeserializeObject<List<BlockInfo>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "blocks.json")))));

        static Catalog C { get { return Cat.Value; } }

        [Theory]
        [InlineData("CubeBlock/LargeBlockArmorBlock", "heavy", "CubeBlock/LargeHeavyBlockArmorBlock")]
        [InlineData("CubeBlock/LargeHeavyBlockArmorSlope", "light", "CubeBlock/LargeBlockArmorSlope")]
        [InlineData("CubeBlock/SmallBlockArmorBlock", "heavy", "CubeBlock/SmallHeavyBlockArmorBlock")]
        [InlineData("CubeBlock/LargeBlockArmorBlock", "concrete", "CubeBlock/GW_LG_Concrete_Block")]
        [InlineData("CubeBlock/LargeHeavyBlockArmorSlope", "reinforced", "CubeBlock/GW_LG_ReinforcedConcrete_Slope")]
        [InlineData("CubeBlock/LargeBlockArmorCornerInv", "condensedconcrete", "CubeBlock/GW_LG_Condensed_ReinforcedConcrete_Corner_Inv")]
        [InlineData("CubeBlock/LargeHalfSlopeArmorBlock", "concrete", "CubeBlock/GW_LG_Concrete_Half_Block_Slope")]
        [InlineData("CubeBlock/LargeBlockArmorBlock", "condensedheavy", "CubeBlock/GW_CondensedArmor_LargeHeavyBlockArmorBlock")]
        [InlineData("CubeBlock/GW_LG_Concrete_Block", "light", "CubeBlock/LargeBlockArmorBlock")]
        [InlineData("CubeBlock/GW_CondensedArmor_LargeHeavyBlockArmorSlope", "heavy", "CubeBlock/LargeHeavyBlockArmorSlope")]
        [InlineData("CubeBlock/GW_BR_Light_PanelThickID_1x5", "heavy", "CubeBlock/GW_BR_Heavy_PanelThickID_1x5")]
        [InlineData("CubeBlock/GW_BR_Light_PanelThickID_1x5", "condensedheavy", "CubeBlock/GW_BR_HeavyArmor_PanelThickID_1x5")]
        [InlineData("CubeBlock/GW_BR_Heavy_RampID_1x3", "reinforced", "CubeBlock/GW_BR_Reinforced_RampID_1x3")]
        [InlineData("CubeBlock/GW_BR_Condensed_SlopeID_1x8", "light", "CubeBlock/GW_BR_Light_SlopeID_1x8")]
        public void Converts_shape_for_shape(string from, string tier, string to)
        {
            Assert.Equal(to, C.Target(from, tier));
        }

        [Fact]
        public void Small_grid_has_no_concrete()
        {
            Assert.Null(C.Target("CubeBlock/SmallBlockArmorBlock", Tiers.Concrete));
            Assert.Null(C.Target("CubeBlock/GW_BR_Light_PanelThickID_1x5_S", Tiers.Reinforced));
            Assert.Equal("CubeBlock/GW_BR_Heavy_PanelThickID_1x5_S", C.Target("CubeBlock/GW_BR_Light_PanelThickID_1x5_S", Tiers.Heavy));
        }

        [Fact]
        public void Concrete_has_only_the_six_basic_shapes()
        {
            // a vanilla shape concrete doesn't have stays as it is
            Assert.Null(C.Target("CubeBlock/LargeBlockArmorRoundSlope", Tiers.Concrete));
            Assert.Equal("CubeBlock/LargeHeavyBlockArmorRoundSlope", C.Target("CubeBlock/LargeBlockArmorRoundSlope", Tiers.Heavy));
        }

        [Fact]
        public void Every_pair_keeps_type_grid_size_and_cells()
        {
            int pairs = 0;
            foreach (var id in C.ArmorIds.ToList())
                foreach (var t in Tiers.All)
                {
                    var to = C.Target(id, t);
                    if (to == null || to == id) continue;
                    var a = C.Info(id); var b = C.Info(to);
                    Assert.Equal(a.Type, b.Type);
                    Assert.Equal(a.Cube, b.Cube);
                    Assert.Equal(a.SizeKey, b.SizeKey);
                    Assert.Equal(t, C.TierOf(to));
                    Assert.Equal(C.TierOf(id), C.TierOf(C.Target(to, C.TierOf(id)))); // and back again
                    pairs++;
                }
            Assert.True(pairs > 2000, "only " + pairs + " pairs");
        }

        [Fact]
        public void Covers_the_mod_families()
        {
            var counts = Tiers.All.ToDictionary(t => t, t => C.ArmorIds.Count(id => C.TierOf(id) == t));
            // 84 BRASS shapes per family per grid size; concrete tiers: 84 BRASS + 6 basic, large only
            Assert.True(counts[Tiers.Light] >= 168 + 50, "light " + counts[Tiers.Light]);
            Assert.True(counts[Tiers.Heavy] >= 168 + 50, "heavy " + counts[Tiers.Heavy]);
            Assert.True(counts[Tiers.CondensedHeavy] >= 168 + 50, "condensed heavy " + counts[Tiers.CondensedHeavy]);
            Assert.Equal(90, counts[Tiers.Concrete]);
            Assert.Equal(90, counts[Tiers.Reinforced]);
            Assert.Equal(90, counts[Tiers.CondensedConcrete]);
        }

        [Fact]
        public void Non_armor_is_ignored()
        {
            Assert.Null(C.TierOf("CubeBlock/LargeBlockStructural_Platform"));
            Assert.Null(C.TierOf("Drill/LargeBlockDrillReskin"));
            Assert.Null(C.TierOf("CubeBlock/Nope"));
        }

        static IEnumerable<GridBlock> Many(string id, int n, bool built = true) { return Enumerable.Repeat(new GridBlock(id, built), n); }

        [Fact]
        public void Light_to_heavy_cost_is_new_minus_old()
        {
            // server prices: light cube 20 plate; heavy cube 115 plate + 40 grid
            var blocks = Many("CubeBlock/LargeBlockArmorBlock", 10)
                .Concat(Many("CubeBlock/LargeHeavyBlockArmorBlock", 3))
                .Concat(Many("CubeBlock/LargeBlockArmorBlock", 2, false))
                .Concat(Many("CubeBlock/LargeBlockStructural_Platform", 5));
            var plan = Planner.Build(C, blocks, Tiers.Heavy, 100);
            Assert.Equal(10, plan.Converted);
            Assert.Equal(3, plan.AlreadyThere);
            Assert.Equal(2, plan.NotFullyBuilt);
            Assert.Equal(950, plan.Net["SteelPlate"]);
            Assert.Equal(400, plan.Net["MetalGrid"]);
            Assert.Empty(plan.ToRefund);
        }

        [Fact]
        public void Heavy_to_light_gives_back()
        {
            var plan = Planner.Build(C, Many("CubeBlock/LargeHeavyBlockArmorBlock", 4), Tiers.Light, 100);
            Assert.Empty(plan.ToPay);
            var back = plan.ToRefund.ToDictionary(kv => kv.Key, kv => kv.Value);
            Assert.Equal(4 * 95, back["SteelPlate"]);
            Assert.Equal(160, back["MetalGrid"]);
        }

        [Fact]
        public void Refund_percent_rounds_down()
        {
            var plan = Planner.Build(C, Many("CubeBlock/LargeBlockArmorBlock", 3), Tiers.Concrete, 50);
            Assert.Equal(75, plan.Net["GW_Concrete"]);          // 3 x 25 concrete
            Assert.Equal(-30, plan.Net["SteelPlate"]);          // half of 60 plate back
        }

        [Fact]
        public void Missing_lists_only_shortfalls()
        {
            var plan = Planner.Build(C, Many("CubeBlock/LargeBlockArmorBlock", 10), Tiers.Heavy, 100);
            var missing = Planner.Missing(plan, new Dictionary<string, long> { { "SteelPlate", 2000 }, { "MetalGrid", 100 } });
            Assert.Single(missing);
            Assert.Equal(300, missing["MetalGrid"]);
            var text = Planner.Describe(plan, "Base", missing);
            Assert.Contains("10 blocks → Heavy armor", text);
            Assert.Contains("950 Steel Plate", text);
            Assert.Contains("NOT ENOUGH", text);
            Assert.Contains("300 Metal Grid", text);
        }

        [Fact]
        public void Nothing_to_do_says_why()
        {
            var plan = Planner.Build(C, Many("CubeBlock/SmallBlockArmorBlock", 5), Tiers.Concrete, 100);
            Assert.Equal(0, plan.Converted);
            Assert.Equal(5, plan.NoShape);
            Assert.Contains("no Concrete version", Planner.Describe(plan, "Rover", null));
        }

        [Theory]
        [InlineData("Heavy", "heavy")]
        [InlineData("heavy+", "condensedheavy")]
        [InlineData("reinforced-concrete", "reinforced")]
        [InlineData("condensed", "condensedconcrete")]
        [InlineData("cheese", null)]
        public void Tier_names(string typed, string tier)
        {
            Assert.Equal(tier, Tiers.Parse(typed));
        }

        [Fact]
        public void Pretty_names()
        {
            Assert.Equal("Steel Plate", Planner.Pretty("SteelPlate"));
            Assert.Equal("Concrete", Planner.Pretty("GW_Concrete"));
        }

        [Fact]
        public void Quotes_expire_and_cooldown_counts_down()
        {
            var q = new QuoteBook();
            var t0 = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc);
            q.Remember(1, Tiers.Heavy, 42, t0);
            Assert.True(q.HasFreshQuote(1, Tiers.Heavy, 42, t0.AddSeconds(60), 120));
            Assert.False(q.HasFreshQuote(1, Tiers.Light, 42, t0.AddSeconds(60), 120));
            Assert.False(q.HasFreshQuote(1, Tiers.Heavy, 43, t0.AddSeconds(60), 120));
            Assert.False(q.HasFreshQuote(1, Tiers.Heavy, 42, t0.AddSeconds(121), 120));
            q.Done(1, t0);
            Assert.False(q.HasFreshQuote(1, Tiers.Heavy, 42, t0, 120));
            Assert.Equal(300, q.CooldownLeft(1, t0, 300));
            Assert.Equal(0, q.CooldownLeft(1, t0.AddSeconds(301), 300));
            Assert.Equal(0, q.CooldownLeft(2, t0, 300));
        }

        [Fact]
        public void Concrete_skin_choice()
        {
            var loaded = new[] { "Clean_Armor", "Concrete_Armor", "GW_Concrete", "Rusty_Armor" };
            Assert.Equal("GW_Concrete", Skins.Pick("auto", loaded));
            Assert.Equal("Concrete_Armor", Skins.Pick("auto", new[] { "Clean_Armor", "Concrete_Armor" }));
            Assert.Null(Skins.Pick("auto", new[] { "Clean_Armor" }));
            Assert.Equal("Rusty_Armor", Skins.Pick("rusty_armor", loaded));
            Assert.Null(Skins.Pick("Missing_Skin", loaded));
            Assert.Null(Skins.Pick("", loaded));
            Assert.Null(Skins.Pick("none", loaded));
            Assert.True(Skins.NeedsConcreteSkin("CubeBlock/GW_LG_Concrete_Slope"));
            Assert.False(Skins.NeedsConcreteSkin("CubeBlock/GW_BR_Concrete_SlopeID_1x2"));
            Assert.False(Skins.NeedsConcreteSkin("CubeBlock/LargeHeavyBlockArmorBlock"));
        }

        [Fact]
        public void Defaults_are_sensible()
        {
            var c = new ArmorConfig();
            Assert.Equal(100, c.RefundPercent);
            Assert.Equal(300, c.CooldownSeconds);
            Assert.Equal("auto", c.ConcreteSkin);
            Assert.Equal(Tiers.All.Length, c.AllowedTiers.Count);
        }

        [Fact]
        public void Config_cleans_itself()
        {
            var path = Path.Combine(Path.GetTempPath(), "gwarmor-test-" + Guid.NewGuid() + ".json");
            File.WriteAllText(path, "{\"RefundPercent\": 150, \"AllowedTiers\": [\"Heavy\", \"bogus\", \"heavy\", \"rc\"]}");
            var cfg = ArmorConfig.LoadOrCreate(path);
            Assert.Equal(100, cfg.RefundPercent);
            Assert.Equal(new List<string> { "heavy", "reinforced" }, cfg.AllowedTiers);
            File.Delete(path);
        }
    }
}

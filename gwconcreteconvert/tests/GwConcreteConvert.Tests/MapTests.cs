// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using GwConcreteConvert.Core;
using Xunit;

public class MapTests
{
    [Theory]
    [InlineData("AQD_LG_ReinforcedConcrete_Block", "GW_LG_ReinforcedConcrete_Block")]
    [InlineData("AQD_LG_Concrete_Slope", "GW_LG_Concrete_Slope")]
    [InlineData("AQD_BR_Ramp_1x2", "GW_BR_Ramp_1x2")]
    [InlineData("AQD_Condensed_HeavyArmor_Block", "GW_CondensedArmor_HeavyArmor_Block")]
    [InlineData("AQD_Comp_Concrete", "GW_Concrete")]
    [InlineData("AQD_BP_StoneIngot_To_Concrete", "GW_Concrete")]
    public void Maps_old_ids(string old, string expected) { Assert.Equal(expected, OldConcrete.Map(old)); }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("LargeBlockArmorBlock")]
    [InlineData("GW_LG_Concrete_Block")]
    [InlineData("AQD_")]
    [InlineData("AQD_LG_")]
    [InlineData("AQD_Mystery_Thing")]
    [InlineData("aqd_LG_Concrete_Block")]
    public void Leaves_other_ids(string id) { Assert.Null(OldConcrete.Map(id)); }

    [Fact]
    public void IsOld_only_for_AQD_prefix()
    {
        Assert.True(OldConcrete.IsOld("AQD_Mystery_Thing"));
        Assert.False(OldConcrete.IsOld("GW_LG_Concrete_Block"));
        Assert.False(OldConcrete.IsOld(null));
    }
}

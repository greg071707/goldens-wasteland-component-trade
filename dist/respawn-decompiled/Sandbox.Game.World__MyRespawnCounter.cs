using System.Collections.Generic;

namespace Sandbox.Game.World;

public class MyRespawnCounter
{
	public Dictionary<long, int> respawnDict;

	public MyRespawnCounter()
	{
		respawnDict = new Dictionary<long, int>();
	}

	public int GetAvailableRespawnCountForPlayer(long playerId)
	{
		if (respawnDict.ContainsKey(playerId))
		{
			return respawnDict[playerId];
		}
		return 0;
	}
}

using System.Threading;
using System.Threading.Tasks;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Utils;

namespace SeasonHub.Leagues;

// Registered as a plain [Injectable]: HttpRouter takes IEnumerable<StaticRouter>, so no
// patching is needed to pick this up. These three are the league routes SPT leaves unhandled.
[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.Routers)]
public sealed class LeagueRouter : StaticRouter
{
    public LeagueRouter(JsonUtil jsonUtil, HttpResponseUtil http, LeagueService leagues)
        : base(
            jsonUtil,
            [
                new RouteAction<EmptyRequestData>(
                    "/client/leagues/state",
                    (_, _, sessionId, _, _) =>
                    {
                        var state = leagues.Settings.Enabled ? leagues.GetState(sessionId) : DisabledState();
                        return new ValueTask<string>(http.GetBody(state));
                    }
                ),
                new RouteAction<EmptyRequestData>(
                    "/client/leagues/leaderboard",
                    (_, _, sessionId, _, _) =>
                    {
                        var board = leagues.GetLeaderboard(sessionId);
                        return new ValueTask<string>(http.GetBody(board));
                    }
                ),
                new RouteAction<EmptyRequestData>(
                    "/client/leagues/acknowledge",
                    (_, _, sessionId, _, _) =>
                    {
                        if (leagues.Settings.Enabled)
                        {
                            leagues.Acknowledge(sessionId);
                        }

                        return new ValueTask<string>(http.NullResponse());
                    }
                ),
            ]
        )
    {
    }

    private static LeaguePlayerState DisabledState()
    {
        return new LeaguePlayerState { Rank = 1, MaxRank = 1, PlayerNotified = true };
    }
}

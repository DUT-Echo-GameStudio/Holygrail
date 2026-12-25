using System;

namespace Holygrail
{
    internal static class DirectorDecision
    {
        public static DirectorBehavior Choose(DirectorSystem director, string actorId, DirectorTarget area,
            DirectorTarget knownPlayer, bool canInvite, out DirectorTarget target)
        {
            var choice = DirectorBehavior.Wait;
            var bestScore = 0f;
            var bestTarget = default(DirectorTarget);

            if (knownPlayer.Kind == DirectorTargetKind.Actor)
            {
                Consider(canInvite ? DirectorBehavior.SeekAlly : DirectorBehavior.Hunt, knownPlayer,
                    canInvite ? 70f : 80f);
            }
            Consider(DirectorBehavior.Explore, area, 50f);

            target = bestTarget;
            return choice;

            void Consider(DirectorBehavior behavior, DirectorTarget candidate, float baseScore)
            {
                if (!director.IsAllowed(actorId, behavior, candidate))
                {
                    return;
                }

                var score = Math.Min(100f, Math.Max(0f, baseScore)) *
                            director.GetUtilityModifier(actorId, behavior, candidate);
                if (score > bestScore)
                {
                    choice = behavior;
                    bestTarget = candidate;
                    bestScore = score;
                }
            }
        }
    }
}

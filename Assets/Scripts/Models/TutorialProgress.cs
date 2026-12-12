namespace EachOneCoin.Gameplay.Tutorial
{
    public enum TutorialStep
    {
        Introduction, Movement, ConnectedPaint, DelayedPaint, MineWarning, Pickup,
        Sprint, Recovery, Attack, ChargedAttack, RouteChoice, Complete
    }

    public sealed class TutorialProgress
    {
        private static readonly TutorialStep[] Steps =
        {
            TutorialStep.Introduction, TutorialStep.Movement, TutorialStep.ConnectedPaint,
            TutorialStep.DelayedPaint, TutorialStep.MineWarning, TutorialStep.Pickup,
            TutorialStep.Sprint, TutorialStep.Recovery, TutorialStep.Attack,
            TutorialStep.ChargedAttack, TutorialStep.RouteChoice, TutorialStep.Complete
        };

        private int index;
        public TutorialStep Step => Steps[index];
        public float SprintDistance { get; private set; }
        public bool PassedFork { get; private set; }

        public bool Complete(TutorialStep completedStep)
        {
            if (Step != completedStep || Step == TutorialStep.Complete) return false;
            index++;
            ResetExercise();
            return true;
        }

        public void AddSprintDistance(float distance)
        {
            if (Step == TutorialStep.Sprint && distance > 0f && !float.IsInfinity(distance)) SprintDistance += distance;
        }

        public void PassFork()
        {
            if (Step == TutorialStep.RouteChoice) PassedFork = true;
        }

        public void ResetExercise()
        {
            SprintDistance = 0f;
            PassedFork = false;
        }
    }
}

using UnityEngine;

public sealed partial class HighlineGame
{
    private enum BalanceCoachStep { Watch, Hold, Release, Done }

    private const string BalanceCoachPreference = "HIGHLINE_BalanceCoachCompleted";
    private const float BalanceCoachMeters = 30f;
    private const float CoachNoticeAngle = 1.45f;
    private const float CoachCenterAngle = 4.6f;
    private const float CoachMissedCenterAngle = 7.2f;
    private BalanceCoachStep balanceCoachStep;
    private bool balanceCoachCompleted;
    private int coachDirection;
    private float coachSuccessUntil;

    private void ResetBalanceCoach()
    {
        balanceCoachStep = balanceCoachCompleted ? BalanceCoachStep.Done : BalanceCoachStep.Watch;
        coachDirection = 0;
        coachSuccessUntil = 0f;
    }

    private void UpdateBalanceCoach(float previousLean, int direction, bool anyArrowHeld)
    {
        if (balanceCoachCompleted || distanceMeters >= BalanceCoachMeters) return;

        float tilt = Mathf.Abs(leanAngle);
        if (balanceCoachStep == BalanceCoachStep.Release)
        {
            if (!anyArrowHeld && tilt <= CoachCenterAngle)
            {
                balanceCoachCompleted = true;
                balanceCoachStep = BalanceCoachStep.Done;
                coachSuccessUntil = balanceTime + 1.10f;
                PlayerPrefs.SetInt(BalanceCoachPreference, 1);
                PlayerPrefs.Save();
                return;
            }

            // Allow a small overshoot while the player reacts, then teach the new direction.
            if (anyArrowHeld && tilt <= CoachMissedCenterAngle) return;
            balanceCoachStep = BalanceCoachStep.Watch;
        }

        if (direction != 0 && direction * previousLean < -CoachNoticeAngle &&
            Mathf.Abs(previousLean) > tilt && tilt <= CoachCenterAngle)
        {
            balanceCoachStep = BalanceCoachStep.Release;
            return;
        }

        if (tilt >= CoachNoticeAngle)
        {
            coachDirection = leanAngle < 0f ? 1 : -1;
            balanceCoachStep = BalanceCoachStep.Hold;
        }
        else balanceCoachStep = BalanceCoachStep.Watch;
    }

    private void DrawBalanceCoach(float width, float height)
    {
        bool success = balanceTime < coachSuccessUntil;
        if (!success && (balanceCoachCompleted || distanceMeters >= BalanceCoachMeters)) return;

        var card = new Rect(width * .5f - 218f, height - 131f, 436f, 64f);
        Color accent = success ? new Color(.49f, .87f, .73f) : new Color(1f, .74f, .42f);
        DrawPanel(card);
        FillRect(new Rect(card.x, card.y, card.width, 3f), accent);
        if (success)
        {
            DrawLabel(card, "좋아요. 몸이 기울 때마다 같은 방법으로 보정하세요.", subtitleStyle);
            return;
        }

        string text;
        if (balanceCoachStep == BalanceCoachStep.Release)
            text = "중심에 가까워졌어요. 지금 방향키를 떼세요.";
        else if (balanceCoachStep == BalanceCoachStep.Hold)
            text = coachDirection > 0 ? "왼쪽으로 기울었어요.  [ → ] 키를 누르세요." :
                "오른쪽으로 기울었어요.  [ ← ] 키를 누르세요.";
        else
            text = "몸이 기울면 반대 방향키를 누르세요.";
        DrawLabel(card, text, alertStyle);
    }
}

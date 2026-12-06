// This class only handles time and recognized numbers.
sealed class Countdown
{
    // A question mark after a type means it can also hold null (no value).
    private double? endTime;
    private int? lastNumber;
    private int? restartCandidate;
    private double candidateTime;

    public int? Remaining(double now)
    {
        if (endTime == null)
        {
            return null;
        }
        int seconds = (int)Math.Ceiling(endTime.Value - now);
        return Math.Max(0, seconds);
    }

    public void Clear()
    {
        endTime = null;
        lastNumber = null;
        restartCandidate = null;
    }

    public void Start(double now)
    {
        endTime = now + 60;
        restartCandidate = null;
    }

    public void MissingIcon()
    {
        restartCandidate = null;
    }

    // Only readings near 60 can be evidence of a new buff.
    private bool IsRestartNumber(int? number, int expected)
    {
        return number.HasValue && number.Value >= 58 && number.Value <= 60
            && number.Value - 1 > expected + 2;
    }

    public void Observe(int? normal, int? high, double now)
    {
        int? expected = Remaining(now);
        int? accepted = null;
        bool restarted = false;

        if (expected.HasValue && expected.Value > 0)
        {
            int? possibleRestart = null;
            if (IsRestartNumber(high, expected.Value))
            {
                possibleRestart = high;
            }
            else if (IsRestartNumber(normal, expected.Value))
            {
                possibleRestart = normal;
            }

            if (possibleRestart.HasValue)
            {
                // Confirm a new buff using two consecutive compatible readings.
                bool confirmed = restartCandidate.HasValue && now - candidateTime <= 0.6
                    && (possibleRestart == restartCandidate || possibleRestart == restartCandidate - 1);
                if (confirmed)
                {
                    accepted = possibleRestart;
                    restarted = true;
                    restartCandidate = null;
                }
                else
                {
                    restartCandidate = possibleRestart;
                    candidateTime = now;
                }
            }
            else
            {
                restartCandidate = null;
                accepted = ClosestNumber(normal, high, expected.Value);
            }
        }
        else
        {
            restartCandidate = null;
            accepted = normal;
            if (accepted == null)
            {
                accepted = high;
            }
            restarted = accepted > 1;
        }

        if (accepted.HasValue)
        {
            // Do not repeatedly extend the timer when the same digit is read.
            if (restarted || endTime == null || accepted != lastNumber)
            {
                endTime = now + Math.Max(0, accepted.Value - 1);
            }
            lastNumber = accepted;
        }
    }

    // Accept only numbers that are close to the current countdown.
    private int? ClosestNumber(int? normal, int? high, int expected)
    {
        int? best = null;
        int bestDifference = 2;
        int?[] numbers = { normal, high };
        for (int i = 0; i < numbers.Length; i++)
        {
            int? number = numbers[i];
            if (number.HasValue)
            {
                int difference = Math.Abs(Math.Max(0, number.Value - 1) - expected);
                if (difference < bestDifference)
                {
                    bestDifference = difference;
                    best = number;
                }
            }
        }
        return best;
    }
}

public static class EndingFlowState
{
    static bool showCreditsOnMenuLoad;

    public static void QueueCreditsOnNextMenuLoad()
    {
        showCreditsOnMenuLoad = true;
    }

    public static bool ConsumeCreditsFlag()
    {
        if (!showCreditsOnMenuLoad)
        {
            return false;
        }

        showCreditsOnMenuLoad = false;
        return true;
    }
}


public static class KeepsakeCheck
{
    public static void Run()
    {
#if UNITY_EDITOR_WIN
        FishCredentials.CheckTemporaryStore();
#endif
        KeepsakeChecks.Run();
        GomokuCheck.Run();
        RagCheck.Run();
        SketchCheck.Run();
        RoomCheck.CheckPet();
    }
}

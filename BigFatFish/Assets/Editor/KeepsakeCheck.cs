public static class KeepsakeCheck
{
    public static void Run()
    {
        KeepsakeChecks.Run();
        GomokuCheck.Run();
        RagCheck.Run();
        SketchCheck.Run();
        RoomCheck.CheckPet();
    }
}

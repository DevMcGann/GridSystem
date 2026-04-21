public enum BuildMode
{
    None,
    Block,
    Wall,
    Door
}

public static class BuildManager
{
    public static BuildMode CurrentMode = BuildMode.None;
}

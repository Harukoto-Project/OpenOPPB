namespace Harukoto.OpenOPPB
{
    public sealed class BoneMatch
    {
        public string LeftName;
        public string RightName;
        public int LeftIndex;
        public int RightIndex;
        public bool FoundBoth;

        public BoneMatch()
        {
            LeftName = string.Empty;
            RightName = string.Empty;
            LeftIndex = -1;
            RightIndex = -1;
            FoundBoth = false;
        }
    }
}

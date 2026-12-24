namespace Survive.Shelter
{
    public sealed class ShelterRoomState
    {
        public ShelterRoomState(bool isCleared = false)
        {
            IsCleared = isCleared;
        }

        public bool IsCleared { get; private set; }

        public bool TryClear()
        {
            if (IsCleared)
            {
                return false;
            }

            IsCleared = true;
            return true;
        }
    }
}

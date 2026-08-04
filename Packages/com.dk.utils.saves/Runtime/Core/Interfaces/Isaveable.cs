namespace Dk_Utils.Saves {
    public interface ISaveable {
        string UniqueID { get; }
        object CaptureState();
        void RestoreState(object state);
    }
}
namespace Dk_Utils.Extensions {
    public static class Misc {
        public static int NextOf(this int value, int size) {
            return (value + 1) % size;
        }
    }
}
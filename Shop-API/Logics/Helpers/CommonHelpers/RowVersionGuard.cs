using Shop_API.Exceptions;

namespace Shop_API.Logics.Helpers.CommonHelpers
{
    public static class RowVersionGuard
    {
        public const string UnsetStamp = "initial";

        private const string StaleMessage = "این مورد بعد از دریافت اطلاعات توسط عملیات دیگری تغییر کرده است. اطلاعات را دوباره دریافت کنید و تغییرات را اعمال کنید.";

        public static void EnsureCurrent(byte[] current, byte[] sent)
        {
            if (!current.AsSpan().SequenceEqual(sent))
            {
                throw new ConflictException(StaleMessage);
            }
        }

        public static void EnsureCurrent(string? current, string sent)
        {
            if (!string.Equals(current ?? UnsetStamp, sent, StringComparison.Ordinal))
            {
                throw new ConflictException(StaleMessage);
            }
        }
    }
}

namespace Net.Share
{
    public readonly struct RequestToken
    {
        public readonly uint value;
        public readonly static RequestToken Default = new(0U);

        public RequestToken(in uint value)
        {
            this.value = value;
        }

        //public static implicit operator RequestToken(uint token)
        //{
        //    return new RequestToken(token);
        //}

        //public static implicit operator uint(RequestToken token)
        //{
        //    return token.value;
        //}
    }
}

using System;

namespace Donacare.Exceptions
{
    public class InvalidDonationException : Exception
    {
        public InvalidDonationException(string message)
            : base(message)
        {
        }
    }
}

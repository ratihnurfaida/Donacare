
using System;
using Donacare.Models;
using Donacare.Exceptions;

namespace Donacare.Factories
{
    public static class DonationFactory
    {
        public static Donation CreateDonation(
            int campaignId,
            int userId,
            decimal amount,
            string paymentMethod,
            string? referenceNumber = null)
        {
            if (amount <= 0)
            {
                throw new InvalidDonationException(
                    "Jumlah donasi harus lebih dari nol."
                );
            }

            return new Donation
            {
                CampaignId = campaignId,
                UserId = userId,
                Amount = amount,
                PaymentMethod = paymentMethod,
                ReferenceNumber = referenceNumber,
                DonationStatus = "Menunggu",
                DonationDate = DateTime.Now
            };
        }
    }
}

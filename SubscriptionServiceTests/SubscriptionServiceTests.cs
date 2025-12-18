using Moq;
using Subscription_Service.Models;
using Subscription_Service.Services;
using Subscription_Service.Services.Interfaces;

namespace SubscriptionServiceTests
{
    public class SubscriptionServiceTests
    {
        private readonly Mock<IMemberRepository> _repo = new();
        private readonly Mock<IPaymentService> _payment = new();
        private readonly Mock<INotificationService> _notify = new();

        private SubscriptionService CreateService()
            => new SubscriptionService(
                _repo.Object,
                _payment.Object,
                _notify.Object);

        /// <summary>
        /// RenewSubscription кидає виняток, якщо користувача не знайдено
        /// </summary>
        [Fact]
        public void RenewSubscription_MemberNotFound_ThrowsException()
        {
            _repo.Setup(r => r.GetById(It.IsAny<int>()))
                 .Returns((Member?)null);

            var service = CreateService();

            Assert.Throws<ArgumentException>(() =>
                service.RenewSubscription(1, 100, 30));
        }

        /// <summary>
        /// RenewSubscription повертає false, якщо оплата не пройшла
        /// </summary>
        [Fact]
        public void RenewSubscription_PaymentFailed_ReturnsFalse()
        {
            var member = new Member { Id = 1 };
            _repo.Setup(r => r.GetById(1)).Returns(member);
            _payment.Setup(p => p.VerifyPayment(1, 100))
                    .Returns(false);

            var service = CreateService();
            var result = service.RenewSubscription(1, 100, 30);

            Assert.False(result);
            _repo.Verify(r => r.Update(It.IsAny<Member>()), Times.Never);
            _notify.Verify(n => n.SendNotification(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        /// <summary>
        /// Успішне продовження підписки оновлює користувача та надсилає повідомлення
        /// </summary>
        [Fact]
        public void RenewSubscription_Success_UpdatesMemberAndSendsNotification()
        {
            var member = new Member { Id = 1, IsActive = false };
            _repo.Setup(r => r.GetById(1)).Returns(member);
            _payment.Setup(p => p.VerifyPayment(1, It.IsAny<decimal>()))
                    .Returns(true);

            var service = CreateService();
            var result = service.RenewSubscription(1, 50, 30);

            Assert.True(result);
            Assert.True(member.IsActive);
            Assert.NotNull(member.SubscriptionEnd);

            _repo.Verify(r => r.Update(member), Times.Once);
            _notify.Verify(n => n.SendNotification("Subscription renewed!", 1), Times.Once);
        }

        /// <summary>
        /// Параметризований тест продовження підписки на різну кількість днів
        /// </summary>
        [Theory]
        [InlineData(7)]
        [InlineData(30)]
        [InlineData(365)]
        public void RenewSubscription_ExtendsSubscription_ForDifferentDays(int days)
        {
            var member = new Member { Id = 1 };
            _repo.Setup(r => r.GetById(1)).Returns(member);
            _payment.Setup(p => p.VerifyPayment(1, It.IsAny<decimal>()))
                    .Returns(true);

            var service = CreateService();
            service.RenewSubscription(1, 10, days);

            Assert.NotNull(member.SubscriptionEnd);
        }

        /// <summary>
        /// Прострочені користувачі деактивуються
        /// </summary>
        [Fact]
        public void DeactivateExpiredMembers_ExpiredMember_Deactivated()
        {
            var members = new[]
            {
                new Member
                {
                    Id = 1,
                    IsActive = true,
                    SubscriptionEnd = DateTime.Now.AddDays(-1)
                }
            };

            _repo.Setup(r => r.GetAll()).Returns(members);

            var service = CreateService();
            service.DeactivateExpiredMembers();

            Assert.False(members[0].IsActive);
            _repo.Verify(r => r.Update(It.IsAny<Member>()), Times.AtLeastOnce);
            _notify.Verify(n => n.SendNotification("Membership expired", 1), Times.Once);
        }
    }
}
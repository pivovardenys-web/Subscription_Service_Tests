using Moq;
using Subscription_Service.Models;
using Subscription_Service.Services;
using Subscription_Service.Services.Interfaces;
using Xunit;

namespace SubscriptionServiceTests
{
    public class MemberServiceTests
    {
        private readonly Mock<IMemberRepository> _repo = new();
        private readonly Mock<IPaymentService> _payment = new();
        private readonly Mock<INotificationService> _notify = new();

        private MemberService CreateService()
            => new MemberService(_repo.Object);

        /// <summary>
        /// GetMember повертає обʼєкт Member, якщо він існує
        /// </summary>
        [Fact]
        public void GetMember_ExistingId_ReturnsMember()
        {
            var member = new Member { Id = 1, IsActive = true };
            _repo.Setup(r => r.GetById(1)).Returns(member);

            var service = CreateService();
            var result = service.GetMember(1);

            Assert.NotNull(result);
            Assert.Equal(1, result!.Id);
        }

        /// <summary>
        /// GetMember повертає null, якщо користувача не знайдено
        /// </summary>
        [Fact]
        public void GetMember_NotExistingId_ReturnsNull()
        {
            _repo.Setup(r => r.GetById(It.IsAny<int>()))
                 .Returns((Member?)null);

            var service = CreateService();
            var result = service.GetMember(999);

            Assert.Null(result);
        }

        /// <summary>
        /// IsActive повертає true для активного користувача
        /// </summary>
        [Fact]
        public void IsActive_ActiveMember_ReturnsTrue()
        {
            _repo.Setup(r => r.GetById(1))
                 .Returns(new Member { IsActive = true });

            var service = CreateService();
            var result = service.IsActive(1);

            Assert.True(result);
        }

        /// <summary>
        /// IsActive повертає false для неактивного користувача
        /// </summary>
        [Fact]
        public void IsActive_InactiveMember_ReturnsFalse()
        {
            _repo.Setup(r => r.GetById(1))
                 .Returns(new Member { IsActive = false });

            var service = CreateService();
            var result = service.IsActive(1);

            Assert.False(result);
        }

        /// <summary>
        /// IsActive повертає false, якщо користувач не існує
        /// </summary>
        [Fact]
        public void IsActive_MemberNotFound_ReturnsFalse()
        {
            _repo.Setup(r => r.GetById(It.IsAny<int>()))
                 .Returns((Member?)null);

            var service = CreateService();
            var result = service.IsActive(1);

            Assert.False(result);
        }
    }
}
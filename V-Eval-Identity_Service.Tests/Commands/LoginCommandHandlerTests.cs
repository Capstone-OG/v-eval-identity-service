using Application.Common.Interfaces;
using Application.Common.Interfaces.Repositories;
using Application.Features.Auth.Commands.Login;
using Domain.Entities.Iam;
using FluentAssertions;
using Moq;
using Xunit;

namespace V_Eval_Identity_Service.Tests.Commands;

public class LoginCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepoMock = new();
    private readonly Mock<IPasswordHasher> _passwordHasherMock = new();
    private readonly Mock<IJwtProvider> _jwtProviderMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly LoginHandler _handler;

    public LoginCommandHandlerTests()
    {
        _handler = new LoginHandler(
            _userRepoMock.Object,
            _refreshTokenRepoMock.Object,
            _passwordHasherMock.Object,
            _jwtProviderMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_ValidActiveUser_ShouldIssueJwtAndSaveRefreshToken()
    {
        var userId = Guid.NewGuid();
        var campusId = Guid.NewGuid();
        var user = new User
        {
            UserId = userId,
            Email = "student@veval.vn",
            FullName = "Nguyễn Văn Bảo",
            PasswordHash = "hashed_pw",
            IsActive = true,
            UserRoles = new List<UserRole>
            {
                new() { Role = new Role { RoleId = Guid.NewGuid(), RoleName = "Student" } }
            }
        };

        _userRepoMock.Setup(x => x.GetByEmailWithRolesAsync("student@veval.vn", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _passwordHasherMock.Setup(x => x.Verify("Secret123!", "hashed_pw")).Returns(true);
        _jwtProviderMock.Setup(x => x.GenerateAccessToken(user, It.IsAny<IEnumerable<string>>())).Returns("jwt_access_token");
        _jwtProviderMock.Setup(x => x.GenerateRefreshToken()).Returns("refresh_token_xyz");
        _userRepoMock.Setup(x => x.GetUserCampusInfoAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((campusId, "Cơ sở 1 - Thủ Đức", (string?)null));

        var res = await _handler.Handle(new LoginCommand { Email = "  STUDENT@veval.vn ", Password = "Secret123!" }, CancellationToken.None);

        res.IsSuccess.Should().BeTrue();
        res.Value!.AccessToken.Should().Be("jwt_access_token");
        res.Value.RefreshToken.Should().Be("refresh_token_xyz");
        res.Value.User.Roles.Should().Contain("Student");
        res.Value.User.CampusId.Should().Be(campusId);
        _refreshTokenRepoMock.Verify(x => x.AddAsync(It.Is<RefreshToken>(t => t.UserId == userId && !t.IsRevoked), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NonExistentEmail_ShouldReturnInvalidCredentials()
    {
        _userRepoMock.Setup(x => x.GetByEmailWithRolesAsync("unknown@veval.vn", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var res = await _handler.Handle(new LoginCommand { Email = "unknown@veval.vn", Password = "Password123!" }, CancellationToken.None);

        res.IsSuccess.Should().BeFalse();
        res.Error.Code.Should().Be("Auth.InvalidCredentials");
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WrongPassword_ShouldReturnInvalidCredentials()
    {
        var user = new User { UserId = Guid.NewGuid(), Email = "student@veval.vn", PasswordHash = "hashed_pw", IsActive = true };
        _userRepoMock.Setup(x => x.GetByEmailWithRolesAsync("student@veval.vn", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _passwordHasherMock.Setup(x => x.Verify("WrongPw!", "hashed_pw")).Returns(false);

        var res = await _handler.Handle(new LoginCommand { Email = "student@veval.vn", Password = "WrongPw!" }, CancellationToken.None);

        res.IsSuccess.Should().BeFalse();
        res.Error.Code.Should().Be("Auth.InvalidCredentials");
        _refreshTokenRepoMock.Verify(x => x.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_InactiveUser_ShouldReturnAccountNotActivatedForbidden()
    {
        var user = new User { UserId = Guid.NewGuid(), Email = "unverified@veval.vn", PasswordHash = "hashed_pw", IsActive = false };
        _userRepoMock.Setup(x => x.GetByEmailWithRolesAsync("unverified@veval.vn", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _passwordHasherMock.Setup(x => x.Verify("Secret123!", "hashed_pw")).Returns(true);

        var res = await _handler.Handle(new LoginCommand { Email = "unverified@veval.vn", Password = "Secret123!" }, CancellationToken.None);

        res.IsSuccess.Should().BeFalse();
        res.Error.Code.Should().Be("Auth.AccountNotActivated");
    }

    [Theory]
    [InlineData("", "Secret123!")]
    [InlineData("student@veval.vn", "")]
    public void Validator_WhenEmailOrPasswordEmpty_ShouldFailValidation(string email, string password)
    {
        var validator = new LoginValidator();
        var result = validator.Validate(new LoginCommand { Email = email, Password = password });
        result.IsValid.Should().BeFalse();
    }
}

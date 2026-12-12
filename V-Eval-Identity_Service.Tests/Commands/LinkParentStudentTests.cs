using Application.Common.Interfaces;
using Application.Common.Interfaces.Repositories;
using Application.Features.Users.ParentLinking;
using FluentAssertions;
using Moq;
using Xunit;

namespace V_Eval_Identity_Service.Tests.Commands;

public class LinkParentStudentTests
{
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();

    [Fact]
    public async Task ConnectByCode_ValidPairingCode_ShouldReturnSuccess()
    {
        var parentId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        _currentUserMock.Setup(x => x.UserId).Returns(parentId);
        _userRepoMock
            .Setup(x => x.ConnectParentToStudentByCodeAsync(parentId, "VE-AB12CD", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ParentLinkResultDto(true, "Liên kết phụ huynh thành công.", studentId, "Nguyễn Văn Bảo", "ACTIVE"));

        var handler = new ConnectParentByCodeHandler(_userRepoMock.Object, _currentUserMock.Object);
        var res = await handler.Handle(new ConnectParentByCodeCommand("VE-AB12CD"), CancellationToken.None);

        res.IsSuccess.Should().BeTrue();
        res.Value!.Success.Should().BeTrue();
        res.Value.StudentId.Should().Be(studentId);
    }

    [Fact]
    public async Task ConnectByCode_ExpiredOrInvalidCode_ShouldReturnValidationError()
    {
        var parentId = Guid.NewGuid();
        _currentUserMock.Setup(x => x.UserId).Returns(parentId);
        _userRepoMock
            .Setup(x => x.ConnectParentToStudentByCodeAsync(parentId, "INVALID99", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ParentLinkResultDto(false, "Mã liên kết không hợp lệ hoặc đã hết hạn.", null, null, null));

        var handler = new ConnectParentByCodeHandler(_userRepoMock.Object, _currentUserMock.Object);
        var res = await handler.Handle(new ConnectParentByCodeCommand("INVALID99"), CancellationToken.None);

        res.IsSuccess.Should().BeFalse();
        res.Error.Code.Should().Be("ParentLink.InvalidCode");
    }

    [Fact]
    public async Task ConnectByCode_UnauthenticatedParent_ShouldReturnUnauthorized()
    {
        _currentUserMock.Setup(x => x.UserId).Returns((Guid?)null);

        var handler = new ConnectParentByCodeHandler(_userRepoMock.Object, _currentUserMock.Object);
        var res = await handler.Handle(new ConnectParentByCodeCommand("VE-AB12CD"), CancellationToken.None);

        res.IsSuccess.Should().BeFalse();
        res.Error.Code.Should().Be("Auth.Unauthorized");
    }

    [Fact]
    public async Task CreateParentLinkRequest_StudentNotFound_ShouldReturnValidationError()
    {
        var parentId = Guid.NewGuid();
        _currentUserMock.Setup(x => x.UserId).Returns(parentId);
        _userRepoMock
            .Setup(x => x.CreateParentLinkRequestAsync(parentId, "missing@veval.vn", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ParentLinkResultDto(false, "Không tìm thấy học sinh.", null, null, null));

        var handler = new CreateParentLinkRequestHandler(_userRepoMock.Object, _currentUserMock.Object);
        var res = await handler.Handle(new CreateParentLinkRequestCommand("missing@veval.vn"), CancellationToken.None);

        res.IsSuccess.Should().BeFalse();
        res.Error.Code.Should().Be("ParentLink.StudentNotFound");
    }

    [Fact]
    public async Task GetStudentParentLinkOverview_WhenUserNotFound_ShouldReturnNotFound()
    {
        var studentId = Guid.NewGuid();
        _currentUserMock.Setup(x => x.UserId).Returns(studentId);
        _userRepoMock
            .Setup(x => x.GetStudentParentLinkOverviewAsync(studentId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentParentLinkOverviewDto?)null);

        var handler = new GetStudentParentLinkOverviewHandler(_userRepoMock.Object, _currentUserMock.Object);
        var res = await handler.Handle(new GetStudentParentLinkOverviewQuery(), CancellationToken.None);

        res.IsSuccess.Should().BeFalse();
        res.Error.Code.Should().Be("User.NotFound");
    }
}

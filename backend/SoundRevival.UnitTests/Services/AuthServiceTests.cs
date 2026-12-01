using Moq;
using SoundRevival.Core.Entities;
using SoundRevival.Core.Exceptions;
using SoundRevival.Core.Interfaces;
using SoundRevival.Core.Services;
using SoundRevival.Dto.Auth;
using SoundRevival.Dto.Constants;

namespace SoundRevival.UnitTests.Services;

public class AuthServiceTests
{
    // xUnit creates a new instance of this class for every test,
    // so these fields are fresh (and the mock has no leftover setups) each time.
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly AuthService _authService;

    private const string FakeToken = "fake-token";

    public AuthServiceTests()
    {
        // Token creation is JwtTokenService's job (tested separately): here it only has to return something.
        _tokenService.Setup(t => t.GenerateToken(It.IsAny<User>())).Returns(FakeToken);
        _passwordHasher.Setup(p => p.HashPassword(It.IsAny<string>())).Returns<string>(password => FakeHash(password));
        _passwordHasher.Setup(p => p.VerifyPassword(It.IsAny<string>(), It.IsAny<string>())).Returns<string, string>((password, hash) => hash == FakeHash(password));

        _authService = new AuthService(_userRepo.Object, _tokenService.Object, _passwordHasher.Object);
    }
    private static string FakeHash(string password) => "hashed:" + password;

    private static User CreateUser(string email, string password) => new()
    {
        Id = Guid.NewGuid(),
        Email = email,
        PasswordHash = FakeHash(password)
    };

    // ---------- LoginAsync ----------

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsTokenAndUserId()
    {
        var user = CreateUser("test@gmail.com", "prova");
        _userRepo.Setup(r => r.FindUserByEmail("test@gmail.com")).ReturnsAsync(user);

        var result = await _authService.LoginAsync(new LoginRequestDto { Email = "test@gmail.com", Password = "prova" });

        Assert.Equal(user.Id, result.UserId);
        Assert.Equal(FakeToken, result.Token);
        _tokenService.Verify(t => t.GenerateToken(user), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_DoesNotGenerateToken()
    {
        _userRepo.Setup(r => r.FindUserByEmail("test@gmail.com")).ReturnsAsync(CreateUser("test@gmail.com", "correct"));

        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            _authService.LoginAsync(new LoginRequestDto { Email = "test@gmail.com", Password = "wrong" }));

        _tokenService.Verify(t => t.GenerateToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ThrowsInvalidCredentials()
    {
        _userRepo.Setup(r => r.FindUserByEmail("unknown@gmail.com")).ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            _authService.LoginAsync(new LoginRequestDto { Email = "unknown@gmail.com", Password = "any" }));
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsInvalidCredentials()
    {
        _userRepo.Setup(r => r.FindUserByEmail("test@gmail.com")).ReturnsAsync(CreateUser("test@gmail.com", "correct"));

        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            _authService.LoginAsync(new LoginRequestDto { Email = "test@gmail.com", Password = "wrong" }));
    }

    [Fact]
    public async Task LoginAsync_EmailWithDifferentCaseAndSpaces_FindsUserByNormalizedEmail()
    {
        var user = CreateUser("test@gmail.com", "prova");
        _userRepo.Setup(r => r.FindUserByEmail("test@gmail.com")).ReturnsAsync(user);

        var result = await _authService.LoginAsync(new LoginRequestDto { Email = " Test@Gmail.COM ", Password = "prova" });

        Assert.Equal(user.Id, result.UserId);
    }

    // Timing can't be asserted; these twins assert its cause (C8, SEC-6): an unknown email and
    // a known email with a wrong password both answer 401 after exactly one BCrypt verification.

    [Fact]
    public async Task LoginAsync_UnknownEmail_VerifiesAgainstDummyHash()
    {
        var request = new LoginRequestDto { Email = "unknownemail@gmail.com", Password = "test" };
        _userRepo.Setup(r => r.FindUserByEmail("unknownemail@gmail.com")).ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => _authService.LoginAsync(request));

        _passwordHasher.Verify(p => p.VerifyAgainstDummyHash(request.Password), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_KnownEmailWrongPassword_DoesNotVerifyAgainstDummyHash()
    {
        var request = new LoginRequestDto { Email = "knownemail@gmail.com", Password = "wrongpassword" };
        _userRepo.Setup(r => r.FindUserByEmail("knownemail@gmail.com")).ReturnsAsync(CreateUser(request.Email, "correctpassword"));

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => _authService.LoginAsync(request));

        // VerifyPassword already spends the time here: a dummy call too would make this branch slower.
        _passwordHasher.Verify(p => p.VerifyAgainstDummyHash(It.IsAny<string>()), Times.Never);
    }

    // ---------- RegisterAsync ----------

    [Fact]
    public async Task RegisterAsync_EmailAlreadyRegistered_ThrowsBusinessRule()
    {
        _userRepo.Setup(r => r.FindUserByEmail("existing@gmail.com")).ReturnsAsync(CreateUser("existing@gmail.com", "test"));

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _authService.RegisterAsync(new RegisterRequestDto { Email = "existing@gmail.com", Password = "test" }));
    }

    [Fact]
    public async Task RegisterAsync_ValidRequest_StoresNormalizedEmailUserRoleAndHashedPassword()
    {
        User? savedUser = null;
        _userRepo.Setup(r => r.FindUserByEmail("new@gmail.com")).ReturnsAsync((User?)null);
        _userRepo.Setup(r => r.AddUser(It.IsAny<User>())).Callback<User>(u => savedUser = u);
        _userRepo.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);

        var result = await _authService.RegisterAsync(new RegisterRequestDto { Email = "  New@Gmail.COM ", Password = "secret" });


        Assert.NotNull(savedUser);
        Assert.Equal("new@gmail.com", savedUser!.Email);
        Assert.Equal(Roles.User, savedUser.Role);
        Assert.NotEqual("secret", savedUser.PasswordHash);
        Assert.Equal(FakeHash("secret"), savedUser.PasswordHash);
        Assert.Equal(savedUser.Id, result.UserId);
        Assert.Equal(FakeToken, result.Token);
        _tokenService.Verify(t => t.GenerateToken(savedUser), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_UniqueViolationOnSave_ThrowsBusinessRule()
    {
        _userRepo.Setup(r => r.FindUserByEmail("race@gmail.com")).ReturnsAsync((User?)null);
        _userRepo.Setup(r => r.SaveChangesAsync())
            .ThrowsAsync(new UniqueConstraintViolationException("save failed",
                new InvalidOperationException()));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _authService.RegisterAsync(new RegisterRequestDto { Email = "race@gmail.com", Password = "x" }));

        Assert.Equal("Email already registered", ex.Message);
    }

    [Fact]
    public async Task RegisterAsync_OtherSaveError_IsNotTranslated()
    {
        _userRepo.Setup(r => r.FindUserByEmail("fk@gmail.com")).ReturnsAsync((User?)null);
        _userRepo.Setup(r => r.SaveChangesAsync())
            .ThrowsAsync(new InvalidOperationException("database unavailable"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _authService.RegisterAsync(new RegisterRequestDto { Email = "fk@gmail.com", Password = "x" }));

        Assert.Equal("database unavailable", ex.Message);

    }

    [Fact]
    public async Task RegisterAsync_SaveReturnsFalse_ThrowsInvalidOperation()
    {
        _userRepo.Setup(r => r.FindUserByEmail("nosave@gmail.com")).ReturnsAsync((User?)null);
        _userRepo.Setup(r => r.SaveChangesAsync()).ReturnsAsync(false);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _authService.RegisterAsync(new RegisterRequestDto { Email = "nosave@gmail.com", Password = "x" }));
    }
}

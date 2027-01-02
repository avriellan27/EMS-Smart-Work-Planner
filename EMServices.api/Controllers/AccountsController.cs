using EMServices.Api.Dtos.Accounts;
using EMServices.Api.Services.Accounts;
using Microsoft.AspNetCore.Mvc;

namespace EMServices.Api.Controllers;

// Accounts and sign in (Faith). Called by EMServices.web.
[ApiController]
[Route("api/accounts")]
public sealed class AccountsController(AccountService accounts) : ControllerBase
{
    [HttpPost("login")]
    public ActionResult<LoginResponse> Login(LoginRequest request) => Ok(accounts.Login(request.Name, request.Password));

    [HttpGet]
    public ActionResult<List<AccountDto>> All() => Ok(accounts.All());

    [HttpGet("{id:int}")]
    public ActionResult<AccountDto> Get(int id) => accounts.Get(id) is AccountDto a ? Ok(a) : NotFound();

    [HttpGet("by-name/{name}")]
    public ActionResult<AccountDto> ByName(string name) => accounts.FindByName(name) is AccountDto a ? Ok(a) : NotFound();

    [HttpPost]
    public ActionResult<AccountDto> Create(CreateAccountRequest request)
    {
        var (account, error) = accounts.Create(request.Name, request.Password);
        return error is null ? Ok(account) : BadRequest(new ErrorResponse(error));
    }

    [HttpPost("{id:int}/check-password")]
    public ActionResult<bool> CheckPassword(int id, PasswordRequest request) => Ok(accounts.CheckPassword(id, request.Password));

    [HttpPut("{id:int}/password")]
    public IActionResult SetPassword(int id, PasswordRequest request) => Result(accounts.SetPassword(id, request.Password));

    [HttpPost("{id:int}/unlock")]
    public IActionResult Unlock(int id) => Result(accounts.Unlock(id));

    [HttpPost("{id:int}/reset-password")]
    public ActionResult<TempPasswordResponse> ResetPassword(int id)
    {
        var error = accounts.ResetPassword(id, out var temp);
        return error is null ? Ok(new TempPasswordResponse(temp)) : BadRequest(new ErrorResponse(error));
    }

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, UpdateAccountRequest request) => Result(accounts.Update(id, request.Name, request.Role));

    [HttpPost("{id:int}/buddy")]
    public IActionResult Buddy(int id, BuddyRequest request) => Result(accounts.PairBuddies(id, request.BuddyId));

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id) => Result(accounts.Delete(id));

    [HttpPost("reset-demo")]
    public IActionResult ResetDemo()
    {
        accounts.ResetDemo();
        return NoContent();
    }

    private IActionResult Result(string? error) => error is null ? NoContent() : BadRequest(new ErrorResponse(error));
}

[ApiController]
[Route("api/activity")]
public sealed class ActivityLogController(AccountService accounts) : ControllerBase
{
    [HttpGet]
    public ActionResult<List<ActivityDto>> Search(string? q) => Ok(accounts.Activity(q));

    [HttpPost]
    public IActionResult Write(LogRequest request)
    {
        accounts.Log(request.UserName, request.Action);
        return NoContent();
    }
}

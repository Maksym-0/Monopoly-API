using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Monopoly.Application.Interfaces.Services;
using Monopoly.Application.DTO.Requests;
using Monopoly.API;
using Monopoly.Application.DTO.Accounts;

namespace Monopoly.Controllers
{
    [ApiController]
    [Route("api/account")]
    public class AccountController : ControllerBase
    {
        private readonly IAccountService _accountService;
        public AccountController(IAccountService accountService)
        {
            _accountService = accountService;
        }
        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetMyData()
        {
            try
            {
                var result = await _accountService.MeAsync(Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value));
                ApiResponse<AccountDto> response = new ApiResponse<AccountDto>(result.Success, result.Message, result.Data);
                return StatusCode((int)result.StatusCode, response);
            }
            catch(Exception ex)
            {
                return CatchInternalServerError(ex);
            }
        }
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] AccountRequest dto)
        {
            try
            {
                var result = await _accountService.RegisterAsync(dto.Name, dto.Password);
                ApiResponse<AccountDto> response = new ApiResponse<AccountDto>(result.Success, result.Message, result.Data);
                return StatusCode((int)result.StatusCode, response);
            }
            catch (Exception ex)
            {
                return CatchInternalServerError(ex);
            }
        }
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] AccountRequest dto)
        {
            try 
            {
                var result = await _accountService.LoginAsync(dto.Name, dto.Password);
                ApiResponse<LoginDto> response = new ApiResponse<LoginDto>(result.Success, result.Message, result.Data);
                return StatusCode((int)result.StatusCode, response);
            }
            catch (Exception ex)
            {
                return CatchInternalServerError(ex);
            }
        }
        [HttpDelete("delete")]
        public async Task<IActionResult> Delete([FromBody] AccountRequest dto)
        {
            try
            {
                var result = await _accountService.DeleteAsync(dto.Name, dto.Password);
                ApiResponse<DeleteAccountDto> response = new ApiResponse<DeleteAccountDto>(result.Success, result.Message, result.Data);
                return StatusCode((int)result.StatusCode, response);
            }
            catch (Exception ex)
            {
                return CatchInternalServerError(ex);
            }
        }

        private IActionResult CatchInternalServerError(Exception ex)
        {
            ApiResponse<object> response = new ApiResponse<object>()
            {
                Success = false,
                Message = ex.Message,
                Data = null
            };
            return StatusCode(500, response);
        }
    }
}
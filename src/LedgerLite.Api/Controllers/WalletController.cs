using LedgerLite.Core;
using Microsoft.AspNetCore.Mvc;

namespace LedgerLite.Api.Controllers;

[ApiController]
[Route("api/wallet")]
public class WalletController(PostgresWallet wallet) : ControllerBase
{
    [HttpPost("deposit")]
    public IActionResult AddMoney(Deposit command) => Run(command);

    [HttpPost("withdraw")]
    public IActionResult TakeMoney(Withdraw command) => Run(command);

    [HttpPost("transfer")]
    public IActionResult SendMoney(Transfer command) => Run(command);

    [HttpGet("balance/{id}")]
    public long Balance(Guid id) => wallet.GetBalance(id);

    [HttpPost("rebuild")]
    public IActionResult Rebuild()
    {
        wallet.Rebuild();
        return Ok("Rebuilt");
    }

    private IActionResult Run(WalletCommand command)
    {
        var result = wallet.Handle(command);
        return result == Result.Rejected ? BadRequest("Rejected") : Ok(result.ToString());
    }
}
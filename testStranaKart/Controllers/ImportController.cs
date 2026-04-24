using Microsoft.AspNetCore.Mvc;
using testStranaKart.Interfaces;

namespace testStranaKart.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ImportController : ControllerBase
    {
        private readonly IOfficeImportService _officeImportService;
        private readonly ILogger<ImportController> _logger;

        public ImportController(
            IOfficeImportService terminalImportService,
            ILogger<ImportController> logger)
        {
            _officeImportService = terminalImportService;
            _logger = logger;
        }

        [HttpPost("offices")]
        public async Task<IActionResult> ImportOffices(CancellationToken cancellationToken)
        {
            try
            {
                await _officeImportService.ImportAsync(cancellationToken);

                return Ok(new
                {
                    message = "Импорт офисов завершён"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при ручном запуске импорта");

                return StatusCode(500, new
                {
                    message = "Ошибка при импорте офисов"
                });
            }
        }
    }
}
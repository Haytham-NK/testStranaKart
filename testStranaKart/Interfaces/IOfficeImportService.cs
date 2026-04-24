namespace testStranaKart.Interfaces;

public interface IOfficeImportService
{
    Task ImportAsync(CancellationToken cancellationToken = default);
}
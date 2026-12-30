using CafePos.DataAccess.Repositories;
using CafePos.Entities;

namespace CafePos.Business;

public class ReportService
{
    private readonly IReportRepository _reportRepo;

    public ReportService(IReportRepository reportRepo)
    {
        _reportRepo = reportRepo;
    }

    public Task<DailyRevenueReport> GetDailyReportAsync(DateTime date)
        => _reportRepo.GetDailyReportAsync(date);
}

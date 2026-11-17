using OtoYedekParca.Core.Results;
using System.Threading.Tasks;

namespace OtoYedekParca.Service.Interfaces;

public interface IBackupService
{
    Task<ServiceResult<string>> BackupDatabaseAsync(string filePath);
    Task<ServiceResult<bool>> RestoreDatabaseAsync(string filePath);
}

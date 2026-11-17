namespace Application.Interfaces.Services;

public interface IExcelService
{
    byte[] Export<T>(IList<T> data);
}
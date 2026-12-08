namespace Application.Interfaces;

public interface IEmail
{
    Task<bool> Send(string address, string subject, string body);
}
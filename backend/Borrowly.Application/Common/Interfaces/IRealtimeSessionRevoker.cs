namespace Borrowly.Application.Common.Interfaces;

public interface IRealtimeSessionRevoker
{
    void Revoke(int userId);
}
using System;
using System.Threading.Tasks;

namespace OtoYedekParca.Service.Interfaces;

public interface IDatabaseNotificationService
{
    event EventHandler<string>? OnVeriDegisti;
    Task StartListeningAsync();
    void StopListening();
}

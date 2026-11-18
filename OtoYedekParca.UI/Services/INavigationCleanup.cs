namespace OtoYedekParca.UI.Services;

public interface INavigationCleanup
{
    void Cleanup();
}

public interface INavigationAware
{
    void OnNavigatedTo();
}

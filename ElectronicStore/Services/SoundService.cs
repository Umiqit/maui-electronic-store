using Plugin.Maui.Audio;

namespace ElectronicStore.Services;

// Воспроизведение звуковых сигналов приложения (через Plugin.Maui.Audio).
// Плееры создаются лениво, по одному на файл, и переиспользуются.
//
// click.wav   — обычное нажатие кнопки
// error.wav   — ошибка (валидация, отказ БД, неверный вход)
// add.wav     — начало добавления товара/покупателя (по кнопке «Добавить»)
// success.wav — успешное сохранение/добавление
public static class SoundService
{
    private static readonly Dictionary<string, IAudioPlayer> players = new();

    public static void PlayClick() => Play("click.wav");
    public static void PlayError() => Play("error.wav");
    public static void PlayAdd() => Play("add.wav");
    public static void PlaySuccess() => Play("success.wav");

    private static void Play(string fileName)
    {
        try
        {
            if (!players.TryGetValue(fileName, out var player))
            {
                var stream = FileSystem.OpenAppPackageFileAsync(fileName).Result;
                player = AudioManager.Current.CreatePlayer(stream);
                players[fileName] = player;
            }

            player.Seek(0);
            player.Play();
        }
        catch
        {
            // Звук — необязательное украшение, ошибки воспроизведения игнорируем
        }
    }
}

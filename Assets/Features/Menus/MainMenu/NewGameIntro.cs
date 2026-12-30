using Survive.Cutscenes;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Survive.Menus
{
    public static class NewGameIntro
    {
        private const string FirstPage = "OpeningCutscenePage1";
        private const string SecondPage = "OpeningCutscenePage2";
        private const string Shelter = "ShelterDefense";

        public static bool IsAvailable =>
            Application.CanStreamedLevelBeLoaded(FirstPage) &&
            Application.CanStreamedLevelBeLoaded(SecondPage) &&
            Application.CanStreamedLevelBeLoaded(Shelter);

        public static void Play() => LoadPage(FirstPage);

        private static void LoadPage(string page)
        {
            SceneManager.LoadSceneAsync(page, LoadSceneMode.Single).completed += _ =>
            {
                var player = Object.FindObjectOfType<ComicCutscenePlayer>();
                if (!player)
                {
                    Debug.LogError($"Missing comic player in {page}. Opening the shelter.");
                    SceneManager.LoadSceneAsync(Shelter, LoadSceneMode.Single);
                    return;
                }

                player.Completed += Advance;

                void Advance()
                {
                    player.Completed -= Advance;
                    if (page == FirstPage && !player.WasSkipped)
                        LoadPage(SecondPage);
                    else
                        SceneManager.LoadSceneAsync(Shelter, LoadSceneMode.Single);
                }
            };
        }
    }
}

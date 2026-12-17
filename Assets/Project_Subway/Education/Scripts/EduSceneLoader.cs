using UnityEngine;
using UnityEngine.SceneManagement;

namespace SubwayEdu
{
    /// <summary>
    /// 씬 이동 (2장 Button OnClick → public 함수). 씬을 새로 불러오므로 문·핀·마개·도구·조명·UI 상태가 모두 초기화된다.
    /// </summary>
    public class EduSceneLoader : MonoBehaviour
    {
        public const string Practice = "Practice";
        public const string Chapter1 = "Chapter01_Blackout";
        public const string Chapter2 = "Chapter02_Fire";

        public void LoadPractice() => Load(Practice);
        public void LoadChapter1() => Load(Chapter1);
        public void LoadChapter2() => Load(Chapter2);
        public void Restart() => Load(SceneManager.GetActiveScene().name);

        static void Load(string scene)
        {
            Debug.Log("[EDU] 씬 이동: " + scene);
            SceneManager.LoadScene(scene, LoadSceneMode.Single);
        }
    }
}

using IHU.Core;
using UnityEngine;

namespace IHU.UI
{
    // Plain-class view (not a MonoBehaviour): owns a full-screen root panel and
    // rebuilds its contents on show. Keeps scene wiring at zero.
    public abstract class ViewBase
    {
        protected readonly UIManager Ui;
        protected readonly GameController Gc;
        public GameObject Root { get; protected set; }

        public bool Visible { get { return Root != null && Root.activeSelf; } }

        protected ViewBase(Transform parent, UIManager ui, GameController gc, string name, Color bg)
        {
            Ui = ui;
            Gc = gc;
            Root = UIFactory.Panel(parent, name, bg);
            Root.SetActive(false);
        }

        public virtual void SetVisible(bool visible)
        {
            if (Root == null) return;
            if (visible && !Root.activeSelf)
            {
                Rebuild();
                Root.SetActive(true);
            }
            else if (!visible)
            {
                Root.SetActive(false);
            }
        }

        public void Hide()
        {
            if (Root != null) Root.SetActive(false);
        }

        protected virtual void Rebuild() { }

        protected void ClearRoot()
        {
            ClearChildren(Root.transform);
        }

        public static void ClearChildren(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--)
                Object.Destroy(t.GetChild(i).gameObject);
        }
    }
}

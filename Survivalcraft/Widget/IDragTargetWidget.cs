namespace Game
{
	public interface IDragTargetWidget
	{
        void DragOut(Widget dragWidget, object data);

        void DragIn(Widget dragWidget, object data);

        void DragOver(Widget dragWidget, object data);

		void DragDrop(Widget dragWidget, object data);
	}
}

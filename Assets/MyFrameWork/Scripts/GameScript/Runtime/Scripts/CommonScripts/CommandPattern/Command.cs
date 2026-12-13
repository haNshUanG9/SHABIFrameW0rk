namespace Windsmoon
{
    public abstract class Command
    {
        #region methods
        public abstract void Execute();
        public abstract void Undo();

        public override string ToString()
        {
            return "指令提示!";
        }
        #endregion
    }
}

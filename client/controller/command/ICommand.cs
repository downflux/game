namespace DF.Controller.Command;

public interface ICommand
{
  public bool SetState(DF.Lib.State v);
  public DF.Lib.State State();

  // TODO(minkezhang): Implement.
  // public void Reconcile();
  public void Cancel();
  public void Execute();
}

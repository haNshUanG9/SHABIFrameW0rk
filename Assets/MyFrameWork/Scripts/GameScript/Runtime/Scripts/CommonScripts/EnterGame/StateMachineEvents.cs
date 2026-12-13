using System;
using MonsterLove.StateMachine;
using QFramework;

public static class StateMachineEvents
{
    // One transition implementation, with an optional QFramework event source.
    public static IUnRegister BindEvents<T>(this StateMachine<T> machine, IArchitectureEvents events)
        where T : struct, Enum, IConvertible, IComparable
    {
        var host = machine.Component;
        if (!host) throw new InvalidOperationException("状态机宿主已销毁");
        var subscription = events.RegisterEvent<T>(state =>
        {
            if (host) machine.ChangeState(state);
        });
        var registration = host.destroyCancellationToken.Register(subscription.UnRegister);
        return new CustomUnRegister(() =>
        {
            registration.Dispose();
            subscription.UnRegister();
        });
    }
}

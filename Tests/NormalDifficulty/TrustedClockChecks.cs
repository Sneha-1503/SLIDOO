using System;
using Slidoo;

static class TrustedClockChecks
{
    public static int Run()
    {
        int checks=0;
        void Check(bool ok){if(!ok)throw new Exception("Trusted clock check failed: "+checks);checks++;}
        var clock=new TrustedDayClock();
        Check(!clock.TryDay(0,out _));
        Check(!clock.Accept("not a timestamp",0));
        Check(clock.Accept("2026-12-11T12:00:00.123456Z",100));
        Check(clock.TryDay(101,out var day) && day=="2026-12-11");
        // No local wall-clock or timezone is passed into eligibility: only elapsed monotonic time.
        Check(clock.TryDay(999,out day) && day=="2026-12-11");
        Check(!clock.TryDay(1000,out _));
        Check(!clock.TryDay(99,out _));
        Check(clock.Accept("2026-12-11T23:59:59Z",2000));
        Check(clock.TryDay(2000.5,out _));
        Check(!clock.TryDay(2001,out _));
        Check(clock.Accept("2026-12-12T00:00:01Z",2002));
        Check(clock.TryDay(2002,out day) && day=="2026-12-12");
        clock.Invalidate();Check(!clock.TryDay(2003,out _));
        Check(!new TrustedDayClock().TryDay(0,out _));
        Check(clock.Accept("2026-12-12T01:00:00+05:30",2100));
        Check(clock.TryDay(2101,out day) && day=="2026-12-11");
        return checks;
    }
}

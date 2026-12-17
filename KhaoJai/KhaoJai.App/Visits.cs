using Foundation;
using KhaoJai.Core;
using UserNotifications;

namespace KhaoJai.App;

internal static class Visits
{
    static readonly SemaphoreSlim serial = new(1);
    static readonly string[] slots = Enumerable.Range(0,7).Select(i=>"visit."+i).ToArray();
    internal static VisitTime Current => new(Preferences.Get("visit.hour",18),Preferences.Get("visit.start",21),Preferences.Get("visit.end",8));
    internal static bool Enabled => Preferences.Get("visit.enabled",false);
    internal static async Task<string> Update(VisitTime? plan = null,bool off = false)
    {
        await serial.WaitAsync();
        var center = UNUserNotificationCenter.Current;
        try
        {
            if (plan != null && !plan.Allowed(plan.Hour)) return "Choose a time outside quiet hours and two different quiet limits.";
            if (plan != null) await center.RequestAuthorizationAsync(UNAuthorizationOptions.Alert);
            center.RemovePendingNotificationRequests(slots);
            center.RemoveDeliveredNotifications(slots);
            var enabled = !off && (plan != null || Enabled);
            Preferences.Set("visit.enabled",false);
            if (!enabled) return "Reminders off";
            if ((await center.GetNotificationSettingsAsync()).AuthorizationStatus != UNAuthorizationStatus.Authorized)
                return "Notifications unavailable. Check iPhone Settings and opt in again.";
            var p = plan ?? Current;
            var now = DateTime.Now;
            // Never reissue an elapsed slot after clock rollback or changing time.
            var watermark = Preferences.Get("visit.watermark",DateTime.MinValue);
            var prior = Preferences.Get("visit.next",DateTime.MaxValue);
            if ((prior <= now && now.TimeOfDay >= prior.TimeOfDay && (now.Date-prior.Date).Days<7) || Preferences.Get("visit.zone","") != NSTimeZone.LocalTimeZone.Name && prior != DateTime.MaxValue)
                watermark = now.Date;
            Preferences.Set("visit.watermark",watermark);
            Preferences.Set("visit.zone",NSTimeZone.LocalTimeZone.Name);
            var dates = p.Plan(now,watermark).ToArray();
            if (dates.Length == 0) return "Check your clock and try again.";
            Preferences.Set("visit.next",dates[0]);
            Preferences.Set("visit.hour",p.Hour);
            Preferences.Set("visit.start",p.QuietStart);
            Preferences.Set("visit.end",p.QuietEnd);
            int i = 0;
            foreach (var date in dates)
            {
                using var parts = new NSDateComponents { Year=date.Year, Month=date.Month, Day=date.Day, Hour=date.Hour, Minute=0,
                    Calendar = new NSCalendar(NSCalendarType.Gregorian) };
                using var trigger = UNCalendarNotificationTrigger.CreateTrigger(parts,false);
                using var content = new UNMutableNotificationContent { Title="KhaoJai", Body="Ready for a short practice?" };
                using var request = UNNotificationRequest.FromIdentifier(slots[i++],content,trigger);
                await center.AddNotificationRequestAsync(request);
            }
            Preferences.Set("visit.enabled",true);
            return $"Scheduled through {dates[^1]:ddd d MMM}. Open the app weekly to renew.";
        }
        catch
        {
            center.RemovePendingNotificationRequests(slots);
            Preferences.Set("visit.enabled",false);
            return "Could not schedule. Reminders off.";
        }
        finally { serial.Release(); }
    }
}


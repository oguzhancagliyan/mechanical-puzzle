#import <UIKit/UIKit.h>

extern "C" void GecmeContactTick(void)
{
    if (@available(iOS 13.0, *)) {
        static UIImpactFeedbackGenerator *generator = nil;
        if (generator == nil)
            generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleSoft];
        [generator impactOccurredWithIntensity:0.55];
        [generator prepare];
    }
}

extern "C" void GecmeSelectTick(void)
{
    static UISelectionFeedbackGenerator *generator = nil;
    if (generator == nil)
        generator = [[UISelectionFeedbackGenerator alloc] init];
    [generator selectionChanged];
    [generator prepare];
}

extern "C" void GecmeReleasePop(void)
{
    if (@available(iOS 13.0, *)) {
        static UIImpactFeedbackGenerator *generator = nil;
        if (generator == nil)
            generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
        [generator impactOccurredWithIntensity:0.72];
        [generator prepare];
    }
}

extern "C" void GecmeWinPulse(void)
{
    static UINotificationFeedbackGenerator *generator = nil;
    if (generator == nil)
        generator = [[UINotificationFeedbackGenerator alloc] init];
    [generator notificationOccurred:UINotificationFeedbackTypeSuccess];
    [generator prepare];
}

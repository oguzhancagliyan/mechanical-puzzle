#import <UIKit/UIKit.h>

extern "C" void GecmeContactTick(void)
{
    if (@available(iOS 13.0, *)) {
        static UIImpactFeedbackGenerator *generator = nil;
        if (generator == nil)
            generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleSoft];
        [generator impactOccurredWithIntensity:0.58];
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

extern "C" void GecmeSettleTick(void)
{
    if (@available(iOS 13.0, *)) {
        static UIImpactFeedbackGenerator *generator = nil;
        if (generator == nil)
            generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
        [generator impactOccurredWithIntensity:0.36];
        [generator prepare];
    }
}

extern "C" void GecmeFixedThud(void)
{
    if (@available(iOS 13.0, *)) {
        static UIImpactFeedbackGenerator *generator = nil;
        if (generator == nil)
            generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleRigid];
        [generator impactOccurredWithIntensity:0.68];
        [generator prepare];
    }
}

extern "C" void GecmeReleasePop(void)
{
    if (@available(iOS 13.0, *)) {
        static UIImpactFeedbackGenerator *generator = nil;
        if (generator == nil)
            generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
        [generator impactOccurredWithIntensity:0.74];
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

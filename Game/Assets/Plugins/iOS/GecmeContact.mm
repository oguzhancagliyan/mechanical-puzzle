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

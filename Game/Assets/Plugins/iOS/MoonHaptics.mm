#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>

// Lightweight native iOS Taptic Engine bridge for Geçme · Ay Kapısı.
// Pre-warms UIFeedbackGenerator instances so brass clicks, mechanical detents,
// physical stop thuds, and lock-open chimes feel crisp and instantaneous.
static UIImpactFeedbackGenerator* sLightImpact = nil;
static UIImpactFeedbackGenerator* sMediumImpact = nil;
static UIImpactFeedbackGenerator* sHeavyImpact = nil;
static UIImpactFeedbackGenerator* sRigidImpact = nil;
static UISelectionFeedbackGenerator* sSelection = nil;
static UINotificationFeedbackGenerator* sNotify = nil;

static void EnsureGenerators(void) {
    if (!sLightImpact) {
        sLightImpact = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
        sMediumImpact = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
        sHeavyImpact = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
        if (@available(iOS 13.0, *)) {
            sRigidImpact = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleRigid];
        } else {
            sRigidImpact = sMediumImpact;
        }
        sSelection = [[UISelectionFeedbackGenerator alloc] init];
        sNotify = [[UINotificationFeedbackGenerator alloc] init];
    }
}

extern "C" {

void MoonHaptics_Prepare(void) {
    dispatch_async(dispatch_get_main_queue(), ^{
        EnsureGenerators();
        [sLightImpact prepare];
        [sRigidImpact prepare];
        [sSelection prepare];
    });
}

// kind: 0=Selection, 1=Light, 2=Detent(Rigid), 3=Blocked(Heavy), 4=Success, 5=Warning
void MoonHaptics_Trigger(int kind, float intensity) {
    dispatch_async(dispatch_get_main_queue(), ^{
        EnsureGenerators();
        CGFloat clamped = fmaxf(0.15f, fminf(1.0f, intensity));
        switch (kind) {
            case 0:
                [sSelection selectionChanged];
                [sSelection prepare];
                break;
            case 1:
                if (@available(iOS 13.0, *)) {
                    [sLightImpact impactOccurredWithIntensity:clamped];
                } else {
                    [sLightImpact impactOccurred];
                }
                [sLightImpact prepare];
                break;
            case 2:
                if (@available(iOS 13.0, *)) {
                    [sRigidImpact impactOccurredWithIntensity:clamped];
                } else {
                    [sMediumImpact impactOccurred];
                }
                [sRigidImpact prepare];
                break;
            case 3:
                if (@available(iOS 13.0, *)) {
                    [sHeavyImpact impactOccurredWithIntensity:clamped];
                } else {
                    [sHeavyImpact impactOccurred];
                }
                [sHeavyImpact prepare];
                break;
            case 4:
                [sNotify notificationOccurred:UINotificationFeedbackTypeSuccess];
                [sNotify prepare];
                break;
            case 5:
                [sNotify notificationOccurred:UINotificationFeedbackTypeWarning];
                [sNotify prepare];
                break;
            default:
                break;
        }
    });
}

}

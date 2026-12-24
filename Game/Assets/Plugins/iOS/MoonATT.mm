#import <Foundation/Foundation.h>
#import <AppTrackingTransparency/AppTrackingTransparency.h>

// Native iOS App Tracking Transparency (ATT) bridge for Moonclasp.
// Required by Apple App Store Review Guideline 5.1.2 before serving personalized ads.
// Status codes: 0=NotDetermined, 1=Restricted, 2=Denied, 3=Authorized
typedef void (*MoonAttCallback)(int status);

extern "C" {

int MoonATT_GetStatus(void) {
    if (@available(iOS 14.0, *)) {
        return (int)[ATTrackingManager trackingAuthorizationStatus];
    }
    return 3;
}

void MoonATT_Request(MoonAttCallback callback) {
    if (@available(iOS 14.0, *)) {
        dispatch_async(dispatch_get_main_queue(), ^{
            ATTrackingManagerAuthorizationStatus current = [ATTrackingManager trackingAuthorizationStatus];
            if (current != ATTrackingManagerAuthorizationStatusNotDetermined) {
                if (callback) callback((int)current);
                return;
            }
            [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {
                dispatch_async(dispatch_get_main_queue(), ^{
                    if (callback) callback((int)status);
                });
            }];
        });
    } else {
        if (callback) callback(3);
    }
}

}

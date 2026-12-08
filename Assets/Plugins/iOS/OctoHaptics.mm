#import <UIKit/UIKit.h>

extern "C" void OctoPlayHaptic(int cue)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (@available(iOS 10.0, *))
        {
            static UISelectionFeedbackGenerator *selection;
            static UIImpactFeedbackGenerator *light;
            static UIImpactFeedbackGenerator *medium;
            static UINotificationFeedbackGenerator *notification;
            switch (cue)
            {
                case 0:
                case 2:
                    if (!selection) selection = [UISelectionFeedbackGenerator new];
                    [selection selectionChanged];
                    break;
                case 1:
                    if (!light) light = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
                    [light impactOccurred];
                    break;
                case 3:
                    if (!medium) medium = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
                    [medium impactOccurred];
                    break;
                case 4:
                case 5:
                    if (!notification) notification = [UINotificationFeedbackGenerator new];
                    [notification notificationOccurred:cue == 4 ? UINotificationFeedbackTypeSuccess : UINotificationFeedbackTypeError];
                    break;
            }
        }
    });
}

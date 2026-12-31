#import <UIKit/UIKit.h>

// 0 light, 1 medium, 2 heavy
extern "C" void ShakePhone(int strength)
{
    static UIImpactFeedbackGenerator *generators[3];
    static const UIImpactFeedbackStyle styles[3] = { UIImpactFeedbackStyleLight, UIImpactFeedbackStyleMedium, UIImpactFeedbackStyleHeavy };

    if (!generators[strength])
        generators[strength] = [[UIImpactFeedbackGenerator alloc] initWithStyle:styles[strength]];
    [generators[strength] impactOccurred];
    [generators[strength] prepare];
}

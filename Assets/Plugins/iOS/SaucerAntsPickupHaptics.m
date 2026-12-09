#import <UIKit/UIKit.h>

static UIImpactFeedbackGenerator *PickupImpact(void)
{
    static UIImpactFeedbackGenerator *generator;
    if (generator == nil)
        generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    return generator;
}

void SaucerAntsPreparePickupHaptic(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        [PickupImpact() prepare];
    });
}

void SaucerAntsPlayPickupHaptic(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        UIImpactFeedbackGenerator *generator = PickupImpact();
        [generator impactOccurred];
        [generator prepare];
    });
}

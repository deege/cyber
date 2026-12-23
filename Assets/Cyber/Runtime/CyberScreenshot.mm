#import <UIKit/UIKit.h>

extern "C" void UnitySendMessage(const char *object, const char *method, const char *message);

@interface CyberScreenshot : NSObject
@end

@implementation CyberScreenshot
+ (void)image:(UIImage *)image didFinishSavingWithError:(NSError *)error contextInfo:(void *)context
{
    char *receiver = (char *)context;
    dispatch_async(dispatch_get_main_queue(), ^{
        UnitySendMessage(receiver, "ScreenshotResult", error ? "denied" : "photos");
        free(receiver);
    });
}
@end

extern "C" void CyberSaveScreenshot(const unsigned char *png, int length, const char *receiver)
{
    UIImage *image = [UIImage imageWithData:[NSData dataWithBytes:png length:length]];
    if (!image || ![NSBundle.mainBundle objectForInfoDictionaryKey:@"NSPhotoLibraryAddUsageDescription"])
    {
        UnitySendMessage(receiver, "ScreenshotResult", "error");
        return;
    }
    UIImageWriteToSavedPhotosAlbum(image, CyberScreenshot.class,
        @selector(image:didFinishSavingWithError:contextInfo:), strdup(receiver));
}

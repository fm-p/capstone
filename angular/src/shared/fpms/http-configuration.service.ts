import { Injectable } from '@angular/core';
import { AbpHttpConfigurationService } from 'abp-ng2-module';

@Injectable()
export class FpmsHttpConfigurationService extends AbpHttpConfigurationService {
    override defaultError401 = {
        code: 401,
        message: 'Your sign-in has ended',
        details: 'Sign in again to continue. You will come back to this page; forms that keep a draft bring your entry back.',
        validationErrors: [],
    };

    override handleNonAbpErrorResponse(response: any): void {
        if (response?.status === 0) {
            this.showError({
                code: 0,
                message: 'Not saved: no connection to the farm server',
                details: 'Check the Wi-Fi, then try again. What you typed is still on this page.',
                validationErrors: [],
            });
            return;
        }
        super.handleNonAbpErrorResponse(response);
    }

    override handleTargetUrl(targetUrl: string): void {
        if (!targetUrl || targetUrl === '/') {
            location.reload();
            return;
        }
        super.handleTargetUrl(targetUrl);
    }
}

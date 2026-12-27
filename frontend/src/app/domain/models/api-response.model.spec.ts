import { collectErrorText, isApiResponse, isUserBlockedPayload } from './api-response.model';

describe('api-response helpers', () => {
  it('detects the response pattern and blocked payloads', () => {
    expect(isApiResponse(null)).toBe(false);
    expect(isApiResponse({ succeeded: true, httpCode: 200, data: {} })).toBe(true);
    expect(collectErrorText('USER_BLOCKED', 'bloqueo')).toContain('USER_BLOCKED');
    expect(collectErrorText([{ code: 'USER_BLOCKED' }], null)).toContain('USER_BLOCKED');
    expect(collectErrorText({ code: 'USER_BLOCKED' }, null)).toContain('USER_BLOCKED');
    expect(isUserBlockedPayload(['USER_BLOCKED'], null)).toBe(true);
  });
});

const { describeProvenance } = require('./provenance');

describe('describeProvenance', () => {
  it('describes app-derived metrics', () => {
    expect(describeProvenance('app_derived')).toBe('Computed by Coach App analytics or planning logic');
  });
});

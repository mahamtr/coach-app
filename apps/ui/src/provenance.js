function describeProvenance(kind) {
  switch (kind) {
    case 'imported':
      return 'Direct connector or API data';
    case 'file_derived':
      return 'Deterministically parsed from raw source files';
    case 'app_derived':
      return 'Computed by Coach App analytics or planning logic';
    default:
      throw new Error(`Unsupported provenance kind: ${kind}`);
  }
}

module.exports = {
  describeProvenance,
};

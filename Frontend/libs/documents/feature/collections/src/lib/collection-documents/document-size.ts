const BYTES_PER_KILOBYTE = 1024;
const BYTES_PER_MEGABYTE = BYTES_PER_KILOBYTE * 1024;

/**
 * The size of a file as shown to the user: a translation key and the rounded value it shows.
 */
export interface DocumentSize {
  key: string;
  value: number;
}

/**
 * Rounds the size of a file up to whole kilobytes, or to whole megabytes from one megabyte on.
 *
 * @param sizeBytes The size of the file.
 * @returns The translation key of the unit and the rounded value.
 */
export function documentSize(sizeBytes: number): DocumentSize {
  return sizeBytes < BYTES_PER_MEGABYTE
    ? {
        key: 'documents.documents.size.kilobytes',
        value: Math.max(1, Math.ceil(sizeBytes / BYTES_PER_KILOBYTE)),
      }
    : {
        key: 'documents.documents.size.megabytes',
        value: Math.ceil(sizeBytes / BYTES_PER_MEGABYTE),
      };
}

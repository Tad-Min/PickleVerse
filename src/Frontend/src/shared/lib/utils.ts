import { clsx, type ClassValue } from 'clsx';
import { twMerge } from 'tailwind-merge';

// Gộp các class Tailwind và loại bỏ xung đột.
export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}

/**
 * Presentation-only content for each room (photo, tagline, amenities). The API's Room keeps to the
 * fields the task defines (id, name, capacity, floor), so these are matched by id with a safe fallback.
 * Photos: Unsplash (free to use under the Unsplash License).
 */
export interface RoomDetails {
  image: string;
  tagline: string;
  amenities: string[];
}

const DETAILS: Record<number, RoomDetails> = {
  1: {
    image: 'images/rooms/orbit.jpg',
    tagline: 'A bright round table for quick huddles and 1:1s.',
    amenities: ['TV screen', 'Whiteboard', 'Natural light'],
  },
  2: {
    image: 'images/rooms/nova.jpg',
    tagline: 'Warm wood and a big screen for team syncs.',
    amenities: ['75" display', 'Video calls', 'Whiteboard'],
  },
  3: {
    image: 'images/rooms/atlas.jpg',
    tagline: 'A long table built for workshops and planning days.',
    amenities: ['Projector', 'Video calls', 'Sound system'],
  },
  4: {
    image: 'images/rooms/zenith.jpg',
    tagline: 'City views and quiet focus for small groups.',
    amenities: ['TV screen', 'City view', 'Coffee corner'],
  },
  5: {
    image: 'images/rooms/galaxy.jpg',
    tagline: 'The boardroom for all-hands, demos and client meetings.',
    amenities: ['Dual displays', 'Video calls', 'Sound system', 'Catering'],
  },
};

const FALLBACK: RoomDetails = {
  image: 'images/hero.jpg',
  tagline: 'A comfortable space for your next meeting.',
  amenities: [],
};

export function roomDetails(roomId: number): RoomDetails {
  return DETAILS[roomId] ?? FALLBACK;
}

import type { CourseCatalogDto, CourseDesign } from '../../api-contracts';
import { networkCourse } from '../../network/testing/network-course';

const colors = {
  paper: '#ffffff',
  surface: '#ffffff',
  ink: '#000000',
  muted: '#444444',
  line: '#cccccc',
  primary: '#333399',
  onPrimary: '#ffffff',
  accent: '#ffcc00',
  onAccent: '#000000',
};
const design: CourseDesign = {
  format: 'design/1',
  packId: 'made-up',
  revision: 1,
  view: 'tree',
  type: 'system',
  corners: 'soft',
  palette: { light: colors },
  cover: { mark: 'M', background: 'primary', foreground: 'onPrimary' },
  tree: [
    {
      title: 'Basics',
      topics: [
        { title: 'Beginning', objectiveIds: ['a1', 'b1'] },
        { title: 'Together', objectiveIds: ['meet'] },
      ],
    },
    { title: 'Later on', objectiveIds: ['later'] },
  ],
};

/** The made-up network course, shown as a topic tree. */
export const treeCourse: CourseCatalogDto = { ...networkCourse, design };

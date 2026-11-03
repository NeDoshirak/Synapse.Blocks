export interface CurrentUser {
  userId: string;
  id?: string;
  email: string;
  firstName: string | null;
  lastName: string | null;
  displayName: string;
  teacherDescription: string | null;
  isActive: boolean;
  twoFactorEnabled: boolean;
  roles: string[];
}
export interface AuthStep { nextStep: "authenticated" | "twoFactor" | "authenticatorSetup" }
export interface AuthenticatorSetup { sharedKey: string; authenticatorUri: string }
export interface RecoveryCodes { recoveryCodes: string[] }
export interface InvitationCreated { invitationUrl: string; expiresAt: string }
export interface PendingInvitation { id: string; email: string; expiresAt: string }
export interface TeacherAccount {
  id: string;
  email: string;
  displayName: string;
  firstName: string | null;
  lastName: string | null;
  teacherDescription: string | null;
  isActive: boolean;
  twoFactorEnabled: boolean;
}
export interface PasswordResetLink { resetUrl: string; expiresAt: string }
export interface TeacherLevel { id: string; title: string; currentVersionId: string; version: number; definition: LevelDefinition }
export interface LevelDefinition { id: string; title: string; description: string; objective: string; allowedBlocks: string[]; requiredBlocks: string[]; tests: TestCase[]; introSteps: IntroStep[]; [key: string]: unknown }
export type FactoryMachine = "Crusher" | "Smelter" | "ChemicalPlant" | "Press" | "Assembler";
export type FactoryBuilding = "Miner" | "Conveyor" | "Merger" | "Splitter" | FactoryMachine;
export type FactoryDirection = "North" | "East" | "South" | "West";
export interface FactoryDeposit { x: number; y: number; resource: string; quantity: number; ticksPerItem: number }
export interface FactoryBlockedCell { x: number; y: number }
export interface FactoryRecipeInput { item: string; count: number }
export interface FactoryRecipe { building: FactoryMachine; inputs: FactoryRecipeInput[]; outputItem: string; outputCount: number; processingTicks: number }
export interface FactoryLevelDefinition {
  id: string; order: number; title: string; description: string; storyIntro: string; storySuccess: string; objective: string;
  gridSize: number; tickLimit: number; deposits: FactoryDeposit[]; blockedCells: FactoryBlockedCell[]; deliveryX: number; deliveryY: number;
  allowedBuildings: FactoryBuilding[]; recipes: FactoryRecipe[]; targetItem: string; targetCount: number;
}
export interface FactoryTeacherLevel { id: string; title: string; currentVersionId: string; version: number; definition: FactoryLevelDefinition }
export interface TestCase { id: string; name: string; input: string; expectedOutput: string; hidden: boolean }
export interface IntroStep { id: string; title: string; body: string; mediaUrl: string; [key: string]: unknown }
export interface TeacherCaseLevel { levelId: string; levelVersionId: string; order: number; title: string; displayTitle: string | null }
export interface MarkdownPage { id: string; title: string; currentVersionId: string; version: number; isBuiltIn: boolean; isArchived: boolean }
export interface MarkdownPageVersion { id: string; pageId: string; version: number; title: string; markdown: string; createdAt: string }
export interface MarkdownPageDetail { page: MarkdownPage; currentVersion: MarkdownPageVersion }
export interface MarkdownAsset { id: string; contentType: string; length: number; url: string }
export interface MarkdownPreview { html: string }
export interface TeacherCaseContentItem { id: string; kind: "level" | "factory" | "markdown"; levelVersionId: string | null; factoryLevelVersionId: string | null; markdownPageVersionId: string | null; order: number; title: string; displayTitle: string | null; isBuiltIn: boolean }
export interface TeacherCaseSection { id: string; title: string | null; order: number; items: TeacherCaseContentItem[] }
export type CaseProgressionMode = "Sequential" | "AllOpen";
export interface TeacherCase { id: string; caseType: "orderedLevels"; title: string; description: string; isPublished: boolean; archived: boolean; progressionMode: CaseProgressionMode; sections: TeacherCaseSection[]; itemCount: number; shareLinkActive: boolean }
export interface PlatformCase extends TeacherCase {
  ownerId: string;
  ownerName: string;
  ownerEmail: string;
  createdAt: string;
  updatedAt: string;
}
export interface CaseLevelDraft { levelVersionId: string; displayTitle: string }
export interface CaseContentItemDraft {
  clientId: string;
  kind: "level" | "factory" | "markdown";
  levelVersionId?: string;
  factoryLevelVersionId?: string;
  markdownPageVersionId?: string;
  displayTitle: string;
  canonicalTitle?: string;
  isBuiltIn?: boolean;
}
export interface CaseSectionDraft { clientId: string; title: string; items: CaseContentItemDraft[] }
export interface CaseReport { caseId: string; participants: { displayName: string; bestProgress: number; attempts: { attemptId: string; status: string; startedAt: string; completedAt?: string; completedStepCount: number }[] }[] }

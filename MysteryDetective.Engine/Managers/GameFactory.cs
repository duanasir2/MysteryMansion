using System;
using System.Collections.Generic;
using System.IO;
using MysteryDetective.Core.DataStructures;
using MysteryDetective.Core.Models;
using MysteryDetective.Core.Services;
using MysteryDetective.Engine.Validation;

namespace MysteryDetective.Engine.Managers
{
    // Loads mansion.json + case.json and creates a GameSession,
    // either fresh (New Game) or from saved data (Continue Game).
    // Errors are returned as messages instead of crashing the UI.
    public class GameFactory
    {
        private string casesFolder;

        public GameFactory(string casesFolder)
        {
            this.casesFolder = casesFolder;
        }

        public GameSession CreateNewGame(out string errorMessage)
        {
            CaseData currentCase;
            Graph graph;
            MansionData mansion;
            ScenesData scenes;

            if (!LoadData(out currentCase, out graph, out mansion, out scenes, out errorMessage))
                return null;

            GameSession session = new GameSession(
                currentCase, graph, GetStartingRoom(currentCase), mansion);

            session.AttachScenes(scenes);

            return session;
        }

        public GameSession LoadSavedGame(
            SaveGameData data, out string errorMessage)
        {
            CaseData currentCase;
            Graph graph;
            MansionData mansion;
            ScenesData scenes;

            if (!LoadData(out currentCase, out graph, out mansion, out scenes, out errorMessage))
                return null;

            return GameSession.FromSaveData(
                currentCase, graph, mansion, scenes, data, out errorMessage);
        }

        private bool LoadData(
            out CaseData currentCase,
            out Graph graph,
            out MansionData mansion,
            out ScenesData scenes,
            out string errorMessage)
        {
            currentCase = null;
            graph = null;
            mansion = null;
            scenes = null;
            errorMessage = null;

            string mansionPath = Path.Combine(casesFolder, "mansion.json");
            string casePath = Path.Combine(casesFolder, "case.json");
            string scenesPath = Path.Combine(casesFolder, "scenes.json");

            try
            {
                MansionLoader mansionLoader = new MansionLoader();

                mansion = mansionLoader.LoadMansionData(mansionPath);
                graph = mansionLoader.BuildGraph(mansion);

                currentCase = new CaseLoader().LoadCase(casePath, graph);

                // scenes.json is optional: without it the game still works,
                // the rooms simply have no searchable objects
                if (File.Exists(scenesPath))
                    scenes = new SceneLoader().LoadScenes(scenesPath, graph, currentCase);
            }
            catch (Exception ex)
            {
                errorMessage = "The case files could not be loaded.\n" + ex.Message;
                return false;
            }

            List<string> problems = new CaseValidator().Validate(
                currentCase, graph, GetStartingRoom(currentCase));

            if (problems.Count > 0)
            {
                errorMessage = "The case data is not playable:\n- " +
                               string.Join("\n- ", problems);
                return false;
            }

            return true;
        }

        private static string GetStartingRoom(CaseData currentCase)
        {
            return string.IsNullOrWhiteSpace(currentCase.StartingRoomId)
                ? "R01"
                : currentCase.StartingRoomId;
        }
    }
}

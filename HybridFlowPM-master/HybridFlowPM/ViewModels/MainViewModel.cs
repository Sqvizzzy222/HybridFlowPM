using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using HybridFlowPM.Models;
using HybridFlowPM.Data;
using System.Linq;
using System;

namespace HybridFlowPM.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly AppDbContext _db = new();

    [ObservableProperty]
    private ObservableCollection<Project> _projects;

    [ObservableProperty]
    private Project? _selectedProject;

    [ObservableProperty]
    private ObservableCollection<ProjectTask> _toDoTasks = new();

    [ObservableProperty]
    private ObservableCollection<ProjectTask> _inProgressTasks = new();

    [ObservableProperty]
    private ObservableCollection<ProjectTask> _doneTasks = new();

    [ObservableProperty]
    private ObservableCollection<Phase> _phases = new();

    [ObservableProperty]
    private string _newTaskTitle = "";

    [ObservableProperty]
    private string _newPhaseName = "";

    [ObservableProperty]
    private Phase? _selectedPhaseForNewTask;

    public MainViewModel()
    {
        _db.Database.EnsureCreated();
        _projects = new ObservableCollection<Project>(_db.Projects.ToList());
    }

    // --- Управление Проектами ---

    [RelayCommand]
    private void AddProject()
    {
        var p = new Project { Name = "Новый проект" };
        _db.Projects.Add(p);
        _db.SaveChanges();
        Projects.Add(p);
        SelectedProject = p;
    }

    [RelayCommand]
    private void DeleteProject(Project project)
    {
        if (project == null) return;

        var phases = _db.Phases.Where(ph => ph.ProjectId == project.Id).ToList();
        var phaseIds = phases.Select(ph => ph.Id).ToList();
        var tasks = _db.Tasks.Where(t => phaseIds.Contains(t.PhaseId)).ToList();

        _db.Tasks.RemoveRange(tasks);
        _db.Phases.RemoveRange(phases);
        _db.Projects.Remove(project);
        _db.SaveChanges();

        Projects.Remove(project);
        SelectedProject = Projects.FirstOrDefault();
    }

    [RelayCommand]
    private void SaveChanges()
    {
        _db.SaveChanges();
        // Обновляем списки, чтобы новое имя отобразилось везде
        OnPropertyChanged(nameof(Projects));
        LoadTasks();
        LoadPhases();
    }

    // --- Управление Задачами (Agile) ---

    [RelayCommand]
    private void AddNewTask()
    {
        if (string.IsNullOrWhiteSpace(NewTaskTitle) || SelectedProject == null || SelectedPhaseForNewTask == null) return;

        var task = new ProjectTask
        {
            Title = NewTaskTitle,
            Status = "To Do",
            PhaseId = SelectedPhaseForNewTask.Id
        };

        _db.Tasks.Add(task);
        _db.SaveChanges();

        NewTaskTitle = "";
        LoadTasks();
        LoadPhases();
    }

    [RelayCommand]
    private void AdvanceTask(ProjectTask task)
    {
        if (task == null) return;

        if (task.Status == "To Do") task.Status = "In Progress";
        else if (task.Status == "In Progress") task.Status = "Done";

        _db.SaveChanges();
        LoadTasks();
        LoadPhases();
    }

    [RelayCommand]
    private void DeleteTask(ProjectTask task)
    {
        if (task == null) return;
        _db.Tasks.Remove(task);
        _db.SaveChanges();
        LoadTasks();
        LoadPhases();
    }

    // --- Управление Фазами (Waterfall) ---

    [RelayCommand]
    private void AddPhase()
    {
        if (string.IsNullOrWhiteSpace(NewPhaseName) || SelectedProject == null) return;

        var phase = new Phase
        {
            Name = NewPhaseName,
            ProjectId = SelectedProject.Id,
            StartDate = DateTime.Now,
            EndDate = DateTime.Now.AddDays(14)
        };

        _db.Phases.Add(phase);
        _db.SaveChanges();

        NewPhaseName = "";
        LoadPhases();
    }

    // --- Логика загрузки и синхронизации ---

    partial void OnSelectedProjectChanged(Project? value)
    {
        if (value == null)
        {
            ToDoTasks.Clear();
            InProgressTasks.Clear();
            DoneTasks.Clear();
            Phases.Clear();
            return;
        }
        LoadTasks();
        LoadPhases();
    }

    private void LoadTasks()
    {
        if (SelectedProject == null) return;

        var phaseIds = _db.Phases
            .Where(p => p.ProjectId == SelectedProject.Id)
            .Select(p => p.Id)
            .ToList();

        var allTasks = _db.Tasks
            .Where(t => phaseIds.Contains(t.PhaseId))
            .ToList();

        ToDoTasks = new ObservableCollection<ProjectTask>(allTasks.Where(t => t.Status == "To Do"));
        InProgressTasks = new ObservableCollection<ProjectTask>(allTasks.Where(t => t.Status == "In Progress"));
        DoneTasks = new ObservableCollection<ProjectTask>(allTasks.Where(t => t.Status == "Done"));
    }

    private void LoadPhases()
    {
        if (SelectedProject == null) return;

        var phasesList = _db.Phases.Where(p => p.ProjectId == SelectedProject.Id).ToList();

        foreach (var phase in phasesList)
        {
            var tasks = _db.Tasks.Where(t => t.PhaseId == phase.Id).ToList();
            if (tasks.Any())
            {
                var doneCount = tasks.Count(t => t.Status == "Done");
                phase.Progress = (double)doneCount / tasks.Count * 100;
            }
            else
            {
                phase.Progress = 0;
            }
        }
        Phases = new ObservableCollection<Phase>(phasesList);
    }

    [RelayCommand]
    private void DeletePhase(Phase phase)
    {
        if (phase == null) return;

        // Сначала удаляем все задачи, привязанные к этой фазе
        var tasks = _db.Tasks.Where(t => t.PhaseId == phase.Id).ToList();
        _db.Tasks.RemoveRange(tasks);

        // Затем удаляем саму фазу
        _db.Phases.Remove(phase);
        _db.SaveChanges();

        LoadPhases(); // Обновляем Гант
        LoadTasks();  // Обновляем Канбан (так как задачи удалились)
    }
}